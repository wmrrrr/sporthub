namespace SportHub.Domain;

/// <summary>Порушення бізнес-правила. Веб-шар перетворює його на відповідь 400.</summary>
public class DomainException(string message) : Exception(message);
