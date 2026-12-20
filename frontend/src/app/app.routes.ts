import { Routes } from '@angular/router';
import { ExceptionList } from './exception-list/exception-list';
import { ExceptionDetails } from './exception-details/exception-details';

export const routes: Routes = [
    { path: '', component: ExceptionList },
    { path: 'exceptions/:id', component: ExceptionDetails }
];
