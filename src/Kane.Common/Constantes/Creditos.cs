namespace Kane.Common.Constantes;

public static class Creditos
{
    /// <summary>Teto de qualquer valor vindo de fora (preço, incremento, lance): o leilão soma esses valores em <c>long</c>, e sem teto
    /// um incremento perto de <c>long.MaxValue</c> estoura a soma e grava preço e saldo negativos.</summary>
    public const long ValorMaximo = 1_000_000_000;
}
