// Звернення до REST API. Помилки сервера перетворюються на Error з текстом для користувача.
async function request(method, path, body) {
  const isFile = body instanceof FormData;
  const response = await fetch(`/api/${path}`, {
    method,
    headers: body && !isFile ? { 'Content-Type': 'application/json' } : {},
    body: isFile ? body : body && JSON.stringify(body)
  });
  const text = await response.text();
  const data = text ? JSON.parse(text) : null;
  if (response.ok) return data;

  const error = new Error(messageFrom(response.status, data));
  error.status = response.status;
  throw error;
}

function messageFrom(status, problem) {
  if (problem?.errors) return 'Перевірте правильність заповнення полів.';
  if (status === 403) return 'Недостатньо прав для цієї дії.';
  if (status === 401 && !problem?.title) return 'Увійдіть, щоб продовжити.';
  if (status >= 500) return 'Помилка сервера. Спробуйте ще раз.';
  return problem?.title ?? 'Не вдалося виконати запит.';
}

export const api = {
  get: (path, params = {}) => {
    const query = new URLSearchParams(Object.entries(params).filter(([, v]) => v));
    return request('GET', query.size ? `${path}?${query}` : path);
  },
  post: (path, body) => request('POST', path, body),
  put: (path, body) => request('PUT', path, body),
  delete: path => request('DELETE', path)
};
