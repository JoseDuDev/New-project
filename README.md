# Firebase Google Login Template

Template reutilizavel de login com Google via Firebase, backend em ASP.NET Core, frontend React e persistencia em Postgres.

## Estrutura

- `backend/AuthTemplate.Api`: API ASP.NET Core que valida tokens Firebase e sincroniza usuarios no Postgres.
- `frontend`: tela de login React/Vite com Firebase Auth.
- `docker-compose.yml`: Postgres local para desenvolvimento.

## Fluxo de autenticacao

1. O usuario clica em "Entrar com Google".
2. O Firebase Auth abre o popup do Google e autentica no navegador.
3. O frontend obtem o ID token Firebase.
4. O frontend chama `POST /api/auth/firebase` com `Authorization: Bearer <idToken>`.
5. A API valida o token usando o projeto Firebase configurado.
6. A API cria ou atualiza o usuario na tabela `app_users`.

## Configurar Firebase

1. Crie um projeto no Firebase Console.
2. Ative Authentication > Sign-in method > Google.
3. Adicione `localhost` em Authentication > Settings > Authorized domains para desenvolvimento.
4. Copie a configuracao web do app Firebase.
5. Crie `frontend/.env.local` a partir de `frontend/.env.example`.

## Configurar backend

Edite `backend/AuthTemplate.Api/appsettings.Development.json`:

```json
{
  "Firebase": {
    "ProjectId": "seu-project-id"
  },
  "ConnectionStrings": {
    "Postgres": "Host=localhost;Port=5432;Database=auth_template;Username=postgres;Password=postgres"
  }
}
```

Tambem e possivel usar variaveis de ambiente:

```powershell
$env:Firebase__ProjectId="seu-project-id"
$env:ConnectionStrings__Postgres="Host=localhost;Port=5432;Database=auth_template;Username=postgres;Password=postgres"
```

## Rodar localmente

Suba o banco:

```powershell
docker compose up -d
```

Rode a API:

```powershell
dotnet restore .\backend\AuthTemplate.Api\AuthTemplate.Api.csproj
dotnet run --project .\backend\AuthTemplate.Api\AuthTemplate.Api.csproj
```

Rode o frontend:

```powershell
cd frontend
npm install
npm run dev
```

URLs padrao:

- Frontend: `http://localhost:5173`
- API: `http://localhost:5000`
- Health check: `http://localhost:5000/health`

## Reuso em outros projetos

Copie as pastas `frontend/src` e `backend/AuthTemplate.Api` ou extraia os arquivos de autenticacao:

- Frontend: `src/firebase.js`, `src/api.js`, `src/App.jsx`, `src/styles.css`
- Backend: `Program.cs`, `Data/UserRepository.cs`, `Data/DatabaseInitializer.cs`, `Models/AppUser.cs`

Troque apenas:

- variaveis `VITE_FIREBASE_*`
- `Firebase:ProjectId`
- `ConnectionStrings:Postgres`
- origem CORS em `Cors:AllowedOrigins`
