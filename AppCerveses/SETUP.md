# Configuració d'App Cerveses

## 1. Crear el projecte Supabase
1. Entra a https://supabase.com i crea un projecte nou (pla gratuït).
2. Espera que acabi de provisionar-se.

## 2. Crear la base de dades
1. Ves a **SQL Editor** dins del projecte.
2. Enganxa i executa el contingut de [`supabase/schema.sql`](supabase/schema.sql).
   - Crea la taula `beers` amb RLS i el bucket de Storage `beer-photos`.

## 3. Configurar l'autenticació
1. **Authentication → Providers → Email**: deixa'l activat.
2. Per provar ràpid sense verificar email: **Authentication → Sign In / Up → "Confirm email"** desactivat (opcional).

## 4. Posar les credencials a l'app
1. Ves a **Project Settings → API** i copia:
   - **Project URL**
   - **anon public key**
2. A `AppCerveses.Shared/Config/`, copia `AppConfig.cs.example` → `AppConfig.cs`.
3. Posa els valors a `AppConfig.cs` (aquest fitxer NO es puja al git).

## 5. Executar
- **Web:** `dotnet run --project AppCerveses.Web`
- **Windows (MAUI):** `dotnet build AppCerveses/AppCerveses.csproj -f net10.0-windows10.0.19041.0` i executa, o obre la solució a Visual Studio.

La primera vegada, crea't un compte des de la pantalla **Entrar**.
