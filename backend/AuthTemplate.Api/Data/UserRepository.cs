using AuthTemplate.Api.Models;
using Npgsql;

namespace AuthTemplate.Api.Data;

public sealed class UserRepository(NpgsqlDataSource dataSource)
{
    public async Task EnsureCreatedAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS app_users (
                id uuid PRIMARY KEY,
                firebase_uid text NOT NULL UNIQUE,
                email text NOT NULL,
                display_name text NULL,
                photo_url text NULL,
                provider text NOT NULL,
                created_at timestamptz NOT NULL,
                last_login_at timestamptz NOT NULL
            );

            CREATE INDEX IF NOT EXISTS ix_app_users_email ON app_users (email);
            """;

        await using var command = dataSource.CreateCommand(sql);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<AppUser> UpsertFromFirebaseAsync(FirebaseProfile profile, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO app_users (
                id,
                firebase_uid,
                email,
                display_name,
                photo_url,
                provider,
                created_at,
                last_login_at
            )
            VALUES (
                @id,
                @firebase_uid,
                @email,
                @display_name,
                @photo_url,
                @provider,
                @now,
                @now
            )
            ON CONFLICT (firebase_uid)
            DO UPDATE SET
                email = EXCLUDED.email,
                display_name = EXCLUDED.display_name,
                photo_url = EXCLUDED.photo_url,
                provider = EXCLUDED.provider,
                last_login_at = EXCLUDED.last_login_at
            RETURNING id, firebase_uid, email, display_name, photo_url, provider, created_at, last_login_at;
            """;

        var now = DateTime.UtcNow;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("firebase_uid", profile.FirebaseUid);
        command.Parameters.AddWithValue("email", profile.Email);
        command.Parameters.AddWithValue("display_name", (object?)profile.DisplayName ?? DBNull.Value);
        command.Parameters.AddWithValue("photo_url", (object?)profile.PhotoUrl ?? DBNull.Value);
        command.Parameters.AddWithValue("provider", profile.Provider);
        command.Parameters.AddWithValue("now", now);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("Nao foi possivel sincronizar o usuario autenticado.");
        }

        return new AppUser(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetString(4),
            reader.GetString(5),
            reader.GetDateTime(6),
            reader.GetDateTime(7));
    }
}
