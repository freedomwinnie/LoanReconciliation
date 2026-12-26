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
  selector: 'app-signup',
  styleUrl: './signup.css',
  templateUrl: './signup.html',
})
export class Signup {
  private api = inject(AuthApi);
  private router = inject(Router);

  error = signal<string | null>(null);
  username = signal<string | null>(null);
  password = signal<string | null>(null);
  confirmedPassword = signal<string | null>(null);
  checking = signal(false);
  showPassword = signal(false);

  signup() {
    this.error.set(null);
    var username = this.username()?.trim();
    var password = this.password();
    var confirmedPassword = this.confirmedPassword();

    //Validation first
    if (!username) {
      this.error.set('Missing username.');
      return;
    }
    if (!password || !confirmedPassword) {
      this.error.set('Missing password.');
      return;
    }
    if (username.length < 3 || username.length > 50) {
      this.error.set('Username length must be within 3 to 50');
      return;
    }
    if (password.length < 8) {
      this.error.set('Password length must be at least 8');
      return;
    }
    if (password !== confirmedPassword) {
      this.error.set('Passwords do not match.');
      return;
    }
    this.checking.set(true);

    this.api.signup(username, password).subscribe({
      next: (data) => {
        this.checking.set(false);
        this.router.navigateByUrl('/login');
      },
      error: (e: HttpErrorResponse) => {
        if (e.status === 409) {
          this.error.set('Username is already taken.');
        } else if (e.status === 400) {
          this.error.set('Invalid username or password.');
        } else {
          this.error.set('Signup failed. Please try again.');
        }
        this.checking.set(false);
      },
    });
  }
}
