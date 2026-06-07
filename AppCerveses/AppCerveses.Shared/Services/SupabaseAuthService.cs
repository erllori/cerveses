using System.Text.Json;

namespace AppCerveses.Shared.Services;

public class SupabaseAuthService : IAuthService
{
    /// <summary>Clau on es desen els tokens de sessió a l'emmagatzematge local.</summary>
    private const string SessionKey = "ac-session";

    private readonly Supabase.Client _client;
    private readonly ILocalStore _store;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _coreInitialized;

    public SupabaseAuthService(Supabase.Client client, ILocalStore store)
    {
        _client = client;
        _store = store;
    }

    public bool IsSignedIn => _client.Auth.CurrentUser is not null && _client.Auth.CurrentSession is not null;
    public string? UserEmail => _client.Auth.CurrentUser?.Email;
    public Guid? UserId => Guid.TryParse(_client.Auth.CurrentUser?.Id, out var id) ? id : null;

    public event Action? AuthStateChanged;

    public async Task InitializeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (!_coreInitialized)
            {
                try
                {
                    await _client.InitializeAsync();
                }
                catch
                {
                    // Supabase no configurat o no accessible: l'app carrega igualment.
                }
                _coreInitialized = true;
            }

            // Ja tenim sessió viva en aquest client: res a fer.
            if (IsSignedIn) return;

            // Mira si hi ha una sessió desada i restaura-la. Si l'emmagatzematge
            // encara no està disponible (p.ex. prerender), ho reintentem en la
            // pròxima crida — no marquem res, així que no perdem la restauració.
            string? saved;
            try
            {
                saved = await _store.GetAsync(SessionKey);
            }
            catch
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(saved)) return;

            try
            {
                var tokens = JsonSerializer.Deserialize<StoredSession>(saved);
                if (tokens is not null && !string.IsNullOrEmpty(tokens.RefreshToken))
                {
                    await _client.Auth.SetSession(tokens.AccessToken, tokens.RefreshToken);
                    if (IsSignedIn) AuthStateChanged?.Invoke();
                }
            }
            catch
            {
                // Tokens invàlids o caducats sense possibilitat de refresc: neteja.
                await ClearSavedAsync();
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<string?> SignInAsync(string email, string password)
    {
        try
        {
            await _client.Auth.SignIn(email, password);
            await PersistAsync();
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
            await PersistAsync();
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
        await ClearSavedAsync();
        AuthStateChanged?.Invoke();
    }

    /// <summary>Desa els tokens de la sessió actual a l'emmagatzematge local.</summary>
    private async Task PersistAsync()
    {
        var session = _client.Auth.CurrentSession;
        if (session?.AccessToken is null || session.RefreshToken is null)
        {
            await ClearSavedAsync();
            return;
        }

        var json = JsonSerializer.Serialize(new StoredSession
        {
            AccessToken = session.AccessToken,
            RefreshToken = session.RefreshToken,
        });

        try { await _store.SetAsync(SessionKey, json); }
        catch { /* emmagatzematge no disponible */ }
    }

    private async Task ClearSavedAsync()
    {
        try { await _store.SetAsync(SessionKey, string.Empty); }
        catch { /* emmagatzematge no disponible */ }
    }

    private sealed class StoredSession
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }
}
