import axios from "axios";

function getResponseMessage(data: unknown): string | null {
  if (typeof data === "string" && data.trim()) {
    return data;
  }

  if (
    typeof data === "object" &&
    data !== null &&
    "message" in data &&
    typeof data.message === "string" &&
    data.message.trim()
  ) {
    return data.message;
  }

  return null;
}

export function getApiErrorMessage(
  error: unknown,
  fallback: string,
): string {
  if (!axios.isAxiosError(error)) {
    return fallback;
  }

  if (error.code === "ECONNABORTED" || error.code === "ETIMEDOUT") {
    return "The request timed out. Please try again.";
  }

  if (!error.response) {
    return "The service could not be reached. Check the API connection and try again.";
  }

  const { status, data } = error.response;
  const responseMessage = getResponseMessage(data);

  if (status === 400) {
    return responseMessage ?? "Please check the information and try again.";
  }
  if (status === 401) {
    return "Your session has expired. Please sign in again.";
  }
  if (status === 403) {
    return "Your account is not authorized to perform this action.";
  }
  if (status === 404) {
    return responseMessage ?? "The requested record could not be found.";
  }
  if (status === 429) {
    return "The service is receiving too many requests. Please wait a moment and try again.";
  }
  if (status >= 500) {
    return "The service is temporarily unavailable. Please try again later.";
  }

  return fallback;
}
