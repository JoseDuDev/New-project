import { useEffect, useMemo, useState } from 'react';
import { isFirebaseConfigured, signInWithGoogle, signOutFromGoogle, watchAuthState } from './firebase';
import { syncFirebaseUser } from './api';

export default function App() {
  const [firebaseUser, setFirebaseUser] = useState(null);
  const [appUser, setAppUser] = useState(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');

  const initials = useMemo(() => {
    const source = appUser?.displayName || firebaseUser?.displayName || appUser?.email || '';
    return source
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase())
      .join('');
  }, [appUser, firebaseUser]);

  async function syncUser(user) {
    if (!user) {
      setAppUser(null);
      return;
    }

    const idToken = await user.getIdToken();
    const syncedUser = await syncFirebaseUser(idToken);
    setAppUser(syncedUser);
  }

  useEffect(() => {
    const unsubscribe = watchAuthState(async (user) => {
      setIsLoading(true);
      setError('');
      setFirebaseUser(user);

      try {
        await syncUser(user);
      } catch (currentError) {
        setError(currentError.message);
      } finally {
        setIsLoading(false);
      }
    });

    return unsubscribe;
  }, []);

  async function handleLogin() {
    setIsLoading(true);
    setError('');

    try {
      const credential = await signInWithGoogle();
      setFirebaseUser(credential.user);
      await syncUser(credential.user);
    } catch (currentError) {
      setError(currentError.message || 'Login cancelado ou indisponivel.');
    } finally {
      setIsLoading(false);
    }
  }

  async function handleLogout() {
    setIsLoading(true);
    setError('');

    try {
      await signOutFromGoogle();
      setFirebaseUser(null);
      setAppUser(null);
    } catch (currentError) {
      setError(currentError.message || 'Nao foi possivel encerrar a sessao.');
    } finally {
      setIsLoading(false);
    }
  }

  const userPhoto = appUser?.photoUrl || firebaseUser?.photoURL;
  const userName = appUser?.displayName || firebaseUser?.displayName || 'Usuario autenticado';
  const userEmail = appUser?.email || firebaseUser?.email;

  return (
    <main className="auth-page">
      <section className="auth-shell" aria-label="Login com Google">
        <div className="brand-panel">
          <div className="brand-mark" aria-hidden="true">
            <span>F</span>
          </div>
          <div>
            <p className="eyebrow">Firebase Auth</p>
            <h1>Login Google pronto para seus projetos .NET</h1>
            <p className="brand-copy">
              Autenticacao no navegador, validacao segura na API e perfil persistido no Postgres.
            </p>
          </div>
        </div>

        <div className="login-panel">
          {firebaseUser && appUser ? (
            <div className="account-view">
              <div className="avatar" aria-hidden="true">
                {userPhoto ? <img src={userPhoto} alt="" /> : <span>{initials || 'U'}</span>}
              </div>

              <div className="account-details">
                <p className="status-pill">Conectado</p>
                <h2>{userName}</h2>
                <p>{userEmail}</p>
              </div>

              <dl className="account-meta">
                <div>
                  <dt>Provider</dt>
                  <dd>{appUser.provider}</dd>
                </div>
                <div>
                  <dt>Ultimo login</dt>
                  <dd>{new Date(appUser.lastLoginAt).toLocaleString('pt-BR')}</dd>
                </div>
              </dl>

              <button className="secondary-button" type="button" onClick={handleLogout} disabled={isLoading}>
                Sair
              </button>
            </div>
          ) : (
            <div className="login-view">
              <p className="status-pill">Acesso seguro</p>
              <h2>Entre com sua conta Google</h2>
              <p>
                Use o mesmo componente em diferentes sistemas trocando apenas as variaveis do Firebase e da API.
              </p>

              <button
                className="google-button"
                type="button"
                onClick={handleLogin}
                disabled={isLoading || !isFirebaseConfigured}
              >
                <span className="google-icon" aria-hidden="true">
                  G
                </span>
                {isLoading ? 'Conectando...' : 'Entrar com Google'}
              </button>

              {!isFirebaseConfigured ? (
                <p className="setup-message">Configure o arquivo frontend/.env.local para habilitar o login.</p>
              ) : null}
            </div>
          )}

          {error ? <p className="error-message" role="alert">{error}</p> : null}
        </div>
      </section>
    </main>
  );
}
