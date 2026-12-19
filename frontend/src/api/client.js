/** An error from the API with a message that can be shown as it is. */
export class ApiError extends Error {
  constructor(status, message) {
    super(message);
    this.status = status;
  }
}

/** Picks the most useful text from an ASP.NET Core ProblemDetails response. */
function messageFrom(status, problem) {
  if (status === 429) return 'Too many attempts. Wait a minute and try again.';
  const fieldErrors = problem?.errors ? Object.values(problem.errors).flat() : [];
  return fieldErrors[0] ?? problem?.title ?? 'Something went wrong. Try again in a moment.';
}

/**
 * The single place that talks to the REST API, so the token and the error format are handled once.
 */
export async function request(path, { token, method = 'GET', body, signal } = {}) {
  let response;
  try {
    response = await fetch(`/api${path}`, {
      method,
      signal,
      headers: {
        ...(body && { 'Content-Type': 'application/json' }),
        ...(token && { Authorization: `Bearer ${token}` }),
      },
      body: body && JSON.stringify(body),
    });
  } catch (error) {
    if (error.name === 'AbortError') throw error;
    throw new ApiError(0, 'Cannot reach the server. Check your connection and try again.');
  }

  const data = await response.json().catch(() => null);
  if (!response.ok) throw new ApiError(response.status, messageFrom(response.status, data));
  return data;
}
