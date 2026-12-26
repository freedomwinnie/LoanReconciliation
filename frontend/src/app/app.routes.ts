import { Routes } from '@angular/router';
import { ExceptionList } from './exception-list/exception-list';
import { ExceptionDetails } from './exception-details/exception-details';
import { Login } from './login/login';
import { authGuard } from './auth-guard';
import { Signup } from './signup/signup';

export const routes: Routes = [
  { path: '', component: ExceptionList, canActivate: [authGuard] },
  { path: 'exceptions/:id', component: ExceptionDetails, canActivate: [authGuard] },
  { path: 'login', component: Login },
  { path: 'signup', component: Signup },
];
