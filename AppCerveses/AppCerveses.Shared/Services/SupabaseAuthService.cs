namespace AppCerveses.Shared.Services;

public class SupabaseAuthService : IAuthService
{
    private readonly Supabase.Client _client;
    private bool _initialized;

    public SupabaseAuthService(Supabase.Client client) => _client = client;

    public bool IsSignedIn => _client.Auth.CurrentUser is not null && _client.Auth.CurrentSession is not null;
    public string? UserEmail => _client.Auth.CurrentUser?.Email;
    public Guid? UserId => Guid.TryParse(_client.Auth.CurrentUser?.Id, out var id) ? id : null;

    public event Action? AuthStateChanged;

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        try
        {
            await _client.InitializeAsync();
        }
        catch
        {
            // Supabase no configurat o no accessible: l'app carrega igualment
            // (sense sessió). L'usuari veurà l'opció d'entrar.
        }
        finally
        {
            _initialized = true;
        }
    }

    public async Task<string?> SignInAsync(string email, string password)
    {
        try
        {
            await _client.Auth.SignIn(email, password);
            AuthStateChanged?.Invoke();
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public async Task<string?> SignUpAsync(string email, string password)
    {
        try
        {
            await _client.Auth.SignUp(email, password);
            AuthStateChanged?.Invoke();
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public async Task SignOutAsync()
    {
        await _client.Auth.SignOut();
        AuthStateChanged?.Invoke();
    }
}
