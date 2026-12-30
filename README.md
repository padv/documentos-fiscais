# Documentos fiscais

API em .NET 10 que recebe XMLs de NFe, CTe e NFSe (padrão nacional), grava os dados e publica um evento no RabbitMQ. Um Worker consome os eventos e mantém um resumo mensal por emitente.

## Como rodar

Você precisa do [.NET SDK 10](https://dotnet.microsoft.com/download) e de um RabbitMQ em `localhost:5672`. Pode ser o [instalador](https://www.rabbitmq.com/docs/download), que no Windows exige instalar antes o [Erlang](https://www.erlang.org/downloads) (testei com o Erlang 28.5 e o RabbitMQ 4.4.2), ou, se preferir Docker:

```
docker run -d --name fiscal-rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:4-management
```

O banco é SQLite. O arquivo `fiscal.db` é criado sozinho na primeira execução.

Defina a API key e a chave de criptografia (uma vez só, valem para a API e o Worker):

```
dotnet user-secrets set "Autenticacao:ApiKey" "escolha-uma-chave" --project src/Fiscal.Api
dotnet user-secrets set "Criptografia:Chave" "texto-aleatorio-com-pelo-menos-32-caracteres" --project src/Fiscal.Api
```

Compile uma vez, para os dois projetos não compilarem ao mesmo tempo:

```
dotnet build
```

Depois, em dois terminais:

```
dotnet run --project src/Fiscal.Api
dotnet run --project src/Fiscal.Worker
```

O Swagger fica em http://localhost:5080/swagger. Clique em **Authorize**, informe a API key e envie um dos arquivos da pasta `exemplos`.

## Testes

```
dotnet test
```

Os testes do consumidor usam o RabbitMQ local e são ignorados se ele não estiver rodando.

As regras de dependência entre os projetos também são testadas, em `Fiscal.Testes.Arquitetura`.

### Teste de carga

Com a API e o Worker rodando em Release:

```
dotnet run -c Release --project tests/Fiscal.Testes.Carga -- <api-key>
```

São 30 segundos com 50 envios e 100 consultas por segundo. Ele grava 1.500 notas fictícias, então vale usar outro banco, definindo a variável `ConnectionStrings__Fiscal` antes de subir a API e o Worker.

Resultado em um notebook com Ryzen 7 5825U, tudo na mesma máquina e sem nenhuma falha:

| Cenário | p50 | p95 | p99 |
|---|---|---|---|
| Ingestão | 10 ms | 805 ms | 1.956 ms |
| Consulta | 2 ms | 50 ms | 447 ms |

Os números variam entre execuções. Em outra, a mediana da ingestão subiu para 115 ms, com p95 parecido (828 ms).

A cauda é longa porque o SQLite aceita uma escrita por vez, e a API, o publicador e o Worker disputam essa vez.

## Exemplos de uso

Todas as chamadas exigem o cabeçalho `X-Api-Key`.

| Método | Caminho | O que faz |
|---|---|---|
| POST | `/api/documentos` | Recebe um XML (até 5 MB) |
| GET | `/api/documentos` | Lista com filtros e paginação |
| GET | `/api/documentos/{id}` | Mostra os detalhes |
| GET | `/api/documentos/{id}/xml` | Baixa o XML original |
| PUT | `/api/documentos/{id}` | Atualiza situação e observação |
| DELETE | `/api/documentos/{id}` | Exclui |
| GET | `/api/resumos/{ano}/{mes}` | Resumo mensal por emitente |

Envio:

```
curl -H "X-Api-Key: <api-key>" -F "arquivo=@exemplos/nfe.xml" http://localhost:5080/api/documentos
```

```json
{
  "id": "01a2bd36-11ff-709a-aa24-f29a36135f1e",
  "tipo": "NFe",
  "chave": "***23456784",
  "numero": "1234",
  "serie": "1",
  "dataEmissao": "2026-12-10T14:30:00",
  "emitente": { "documento": "11.***.***/0001-**", "nome": "Papelaria Exemplo Ltda", "uf": "SP" },
  "destinatario": { "documento": "***.982.247-**", "nome": "Maria de Teste", "uf": "RJ" },
  "valorTotal": 150.75,
  "situacao": "Recebido",
  "observacao": null,
  "recebidoEm": "2026-12-28T15:12:47.1033747Z",
  "atualizadoEm": null,
  "versao": 1
}
```

O status é 201 para um documento novo e 200 se ele já existia.

Listagem:

```
curl -H "X-Api-Key: <api-key>" "http://localhost:5080/api/documentos?cnpjEmitente=11222333000181&uf=SP&dataInicial=2026-12-01&dataFinal=2026-12-31&pagina=1&tamanho=20"
```

Atualização, com a `versao` recebida na consulta:

```
curl -X PUT -H "X-Api-Key: <api-key>" -H "Content-Type: application/json" -d '{"situacao":"Conferido","observacao":"Confere com o pedido","versao":1}' http://localhost:5080/api/documentos/<id>
```

As situações são `Recebido`, `EmAnalise`, `Conferido` e `Rejeitado`. Erros seguem o formato Problem Details: 400 para parâmetros inválidos, 401 sem API key, 404 se não existe, 409 em conflito e 422 quando o XML ou uma regra de negócio não é aceita.

## Decisões

```
src/Fiscal.Dominio          regras, sem dependências
src/Fiscal.Aplicacao        casos de uso e interfaces
src/Fiscal.Infraestrutura   banco, criptografia, leitura de XML e RabbitMQ
src/Fiscal.Api              endpoints e publicação dos eventos
src/Fiscal.Worker           consumidor
```

**SQL em vez de MongoDB.** Os três tipos de documento têm os mesmos campos de busca (data, emitente, UF e valor), o índice único resolve a duplicidade, e documento e evento precisam ser gravados na mesma transação. O XML completo fica guardado, então nada se perde por não ter um esquema flexível.

**SQLite.** Dispensa instalar um servidor para avaliar o projeto. Em produção, com várias instâncias, eu usaria PostgreSQL. A troca envolve o provider do EF Core, as migrations e o tratamento do erro de índice único em `RepositorioDocumentos`.

**Idempotência.** A chave de acesso tem índice único, e é o banco que decide quando dois envios chegam juntos. Reenviar o mesmo arquivo devolve o registro existente. A mesma chave com conteúdo diferente retorna 409. A comparação usa o hash do arquivo, então até uma diferença de formatação conta como conteúdo diferente.

**Outbox.** O evento é gravado na mesma transação do documento e publicado em seguida por um serviço da API. Se o RabbitMQ estiver fora do ar, a API continua recebendo e os eventos saem depois.

**Consumo.** O Worker recalcula o resumo do mês a partir dos documentos, em vez de somar o valor recebido. Assim, uma mensagem repetida não altera o resultado. Em caso de falha, há novas tentativas após 5s, 30s e 2min, usando filas de espera com TTL. Depois disso, a mensagem vai para `fiscal.resumos.erros`.

**Atualização limitada.** Só mudam a situação e a observação. O XML é assinado, e alterar valores deixaria o banco diferente do documento oficial.

**Exclusão lógica.** Documentos fiscais têm prazo legal de guarda. O registro some das consultas e volta se o mesmo XML for reenviado.

## Dados sensíveis

- XML, CPF/CNPJ, nomes e chave de acesso (que contém o CNPJ) são gravados com AES-GCM.
- As buscas por CNPJ e chave usam um HMAC, já que o valor criptografado muda a cada gravação.
- CPF, CNPJ e chave saem mascarados nas respostas. Só o download do XML mostra tudo, e fica registrado no log.
- O `ToString()` desses tipos já devolve o valor mascarado, o que evita vazamento acidental em logs.
- O evento leva apenas o id do documento.
- As chaves ficam em user-secrets ou variáveis de ambiente, fora do repositório.
- DTD é proibido na leitura do XML, o que impede XXE.

A observação é texto livre e não é criptografada.

## Limitações e melhorias

- A assinatura digital e o schema XSD não são validados. Seria o próximo passo, pois hoje a API confia em quem envia.
- NFSe só no padrão nacional. Layouts municipais antigos são recusados.
- A API key é única. Com mais de um cliente, eu usaria OAuth2 com permissões separadas, principalmente para baixar o XML, e limite de requisições.
- Perder a chave de criptografia torna os dados irrecuperáveis. Falta um cofre de chaves com rotação.
- O CNPJ vai na URL do filtro e pode aparecer em logs de um proxy.
- Paginação por cursor, porque páginas muito altas ficam lentas com `OFFSET`.
- Métricas, alerta para a fila de erros e uma forma de reprocessá-la.
- Pipeline de CI.
