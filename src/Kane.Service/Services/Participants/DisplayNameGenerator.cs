namespace Kane.Service.Services.Participants;

/// <summary>Nome fictício para o participante anônimo. Não precisa ser único: quem identifica é o Id.</summary>
public interface IDisplayNameGenerator
{
    string Next();
}

public sealed class DisplayNameGenerator : IDisplayNameGenerator
{
    // Só adjetivos invariáveis em gênero, para concordar com qualquer substantivo ("Raposa Veloz", "Lobo Veloz").
    private static readonly string[] Animals =
        ["Raposa", "Coruja", "Tigre", "Lobo", "Falcão", "Garça", "Lontra", "Onça", "Cervo", "Tucano", "Jacaré", "Capivara"];

    private static readonly string[] Adjectives =
        ["Veloz", "Audaz", "Sagaz", "Tenaz", "Ágil", "Hábil", "Fiel", "Leal", "Gentil", "Valente", "Prudente", "Paciente"];

    public string Next() =>
        $"{Animals[Random.Shared.Next(Animals.Length)]} {Adjectives[Random.Shared.Next(Adjectives.Length)]} {Random.Shared.Next(10, 100)}";
}
