import { http } from "@/shared/api/http";

export interface AuthUser {
  login: string;
  fullName: string;
  email: string;
  role: string;
  authSource: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: AuthUser;
}

interface LoginPayload {
  login: string;
  password: string;
  domain?: string | null;
}

export async function login(payload: LoginPayload): Promise<LoginResponse> {
  const { data } = await http.post<LoginResponse>("/api/v1/auth/login", payload);
  return data;
}

export async function getMe(): Promise<AuthUser> {
  const { data } = await http.get<AuthUser>("/api/v1/auth/me");
  return data;
}

export async function logout(): Promise<void> {
  await http.post("/api/v1/auth/logout");
}
