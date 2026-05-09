const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000';

export async function syncFirebaseUser(idToken) {
  const response = await fetch(`${apiBaseUrl}/api/auth/firebase`, {
    method: 'POST',
    headers: {
      Authorization: `Bearer ${idToken}`,
      'Content-Type': 'application/json',
    },
  });

  if (!response.ok) {
    const message = response.status === 401
      ? 'Sessao invalida. Entre novamente com sua conta Google.'
      : 'Nao foi possivel sincronizar o usuario no servidor.';

    throw new Error(message);
  }

  return response.json();
}
