import { HttpClient, HttpStatusCode } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment.development';
import { LoginResponse } from './loginResponse';

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiBaseUrl}/auth`;

  signup(username: string, password: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/register`, { username: username, password: password });
  }

  login(username: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.baseUrl}/login`, { username: username, password: password });
  }
}
