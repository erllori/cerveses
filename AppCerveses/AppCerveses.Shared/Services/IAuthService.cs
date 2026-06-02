namespace AppCerveses.Shared.Services;

/// <summary>Autenticació contra Supabase (un sol usuari, login per email + contrasenya).</summary>
public interface IAuthService
{
    bool IsSignedIn { get; }
    string? UserEmail { get; }
    Guid? UserId { get; }

    /// <summary>Restaura la sessió persistida, si n'hi ha.</summary>
    Task InitializeAsync();

    /// <summary>Inicia sessió. Retorna <c>null</c> si va bé, o el missatge d'error.</summary>
    Task<string?> SignInAsync(string email, string password);

    /// <summary>Registra un usuari nou. Retorna <c>null</c> si va bé, o el missatge d'error.</summary>
    Task<string?> SignUpAsync(string email, string password);

    Task SignOutAsync();

    event Action? AuthStateChanged;
}
