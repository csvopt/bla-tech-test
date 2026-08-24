export interface LoginRequest {
  email: string;
  password: string;
}
export interface RegisterRequest extends LoginRequest {
  name: string;
}
export interface UserResponse {
  id: string;
  name: string;
  email: string;
}
export interface AccessToken {
  token: string;
  expiresAtUtc: string;
}
export interface AuthSession extends AccessToken {}
