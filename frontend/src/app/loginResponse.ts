export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  username: string;
  role: 'Admin' | 'User';
}
