namespace Fiscal.Aplicacao;

public sealed record Pagina<T>(IReadOnlyList<T> Itens, int Numero, int Tamanho, int Total);
