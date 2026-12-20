import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Store } from '@ngrx/store';
import * as ExceptionListActions from '../store/exception-list.actions';
import {
  selectError,
  selectExceptions,
  selectFilter,
  selectLoading,
} from '../store/exception-list-selector'

@Component({
  imports: [RouterLink],
  selector: 'app-exception-list',
  styleUrl: './exception-list.css',
  templateUrl: './exception-list.html',
})

export class ExceptionList {
  private store = inject(Store);
  exceptions = this.store.selectSignal(selectExceptions);
  loading = this.store.selectSignal(selectLoading);
  error = this.store.selectSignal(selectError);
  filter = this.store.selectSignal(selectFilter);

  constructor() { this.store.dispatch(ExceptionListActions.loadExceptions({})) };

  setFilter(status?: 'Open' | 'Resolved') {
    this.store.dispatch(ExceptionListActions.loadExceptions({ status }))
  }

  formatCents(cents: number): string {
    return new Intl.NumberFormat('en-CA', { style: 'currency', currency: 'CAD' })
      .format(cents / 100);
  }
}
