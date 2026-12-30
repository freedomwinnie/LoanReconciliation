import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { MatIconModule, MatIcon } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatInputModule } from '@angular/material/input';

import { AuthApi } from '../auth-api';
import { MatInput } from '@angular/material/input';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { finalize } from 'rxjs';

@Component({
  imports: [
    FormsModule,
    RouterLink,
    MatIconModule,
    MatButtonModule,
    MatCardModule,
    MatInputModule,
    MatInput,
    MatLabel,
    MatFormField,
    MatIcon,
  ],
  selector: 'app-login',
  styleUrl: './login.css',
  templateUrl: './login.html',
})
export class Login {
  private api = inject(AuthApi);
  private route = inject(Router);

  error = signal<string | null>(null);
  username = signal<string | null>(null);
  password = signal<string | null>(null);
  token = signal<string | null>(null);
  role = signal<string | null>(null);
  checking = signal(false);
  showPassword = signal(false);

  demoLogin() {
    //one-click for Demo User login

    this.username.set('User1');
    this.password.set('User123!');

    this.login();
  }

  login() {
    this.error.set(null);
    var username = this.username()?.trim();
    var password = this.password();
    if (!username || !password) {
      this.error.set('Invalid username or password.');
      return;
    }
    this.checking.set(true);
    this.api
      .login(username, password)
      .pipe(
        finalize(() => {
          this.checking.set(false);
        }),
      )
      .subscribe({
        next: (data) => {
          this.token.set(data.token);
          this.username.set(data.username);
          this.role.set(data.role);
          localStorage.setItem('token', data.token);
          localStorage.setItem('role', data.role);
          localStorage.setItem('username', data.username);
          this.route.navigateByUrl('/');
        },
        error: (e: HttpErrorResponse) => {
          if (e.status === 401) {
            this.error.set('Invalid username or password.');
          } else {
            this.error.set('Login failed.');
          }
        },
      });
  }
}
