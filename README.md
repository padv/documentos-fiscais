# Documentos fiscais

API em .NET 10 que recebe XMLs de NFe, CTe e NFSe (padrão nacional), grava os dados e publica um evento no RabbitMQ. Um Worker consome os eventos e mantém um resumo mensal por emitente.

## Como rodar

Você precisa do [.NET SDK 10](https://dotnet.microsoft.com/download) e de um RabbitMQ em `localhost:5672`. Pode ser o [instalador](https://www.rabbitmq.com/docs/download) ou, se preferir Docker:

```
docker run -d --name fiscal-rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:4-management
```

O banco é SQLite. O arquivo `fiscal.db` é criado sozinho na primeira execução.

Defina a API key e a chave de criptografia (uma vez só, valem para a API e o Worker):

```
dotnet user-secrets set "Autenticacao:ApiKey" "escolha-uma-chave" --project src/Fiscal.Api
dotnet user-secrets set "Criptografia:Chave" "texto-aleatorio-com-pelo-menos-32-caracteres" --project src/Fiscal.Api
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
