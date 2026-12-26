import { Component, signal, inject } from '@angular/core';
import { NavigationEnd, RouterOutlet, Router } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { filter } from 'rxjs';
@Component({
  imports: [RouterOutlet, MatToolbarModule, MatButtonModule],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly title = signal('Loan Reconciliation Exceptions');
  private router = inject(Router);

  username = signal(localStorage.getItem('username'));

  logout() {
    localStorage.removeItem('token');
    localStorage.removeItem('role');
    localStorage.removeItem('username');
    this.router.navigateByUrl('/login');
    this.username.set(null);
  }
  constructor() {
    this.router.events.pipe(filter((e) => e instanceof NavigationEnd)).subscribe(() => {
      this.username.set(localStorage.getItem('username'));
    });
  }
}
