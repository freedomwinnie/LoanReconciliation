import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Store } from '@ngrx/store';
import * as ExceptionListActions from '../store/exception-list.actions';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatTableModule } from '@angular/material/table';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import {
  selectError,
  selectExceptions,
  selectFilter,
  selectLoading,
  selectPage,
  selectPageSize,
  selectTotalCount,
} from '../store/exception-list-selector';
import { ExceptionApi } from '../exception-api';
import { LoanApi } from '../loan-api';
import { HttpErrorResponse } from '@angular/common/http';
import { loadExceptions } from '../store/exception-list.actions';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { finalize } from 'rxjs';

@Component({
  imports: [
    RouterLink,
    FormsModule,
    MatButtonToggleModule,
    MatTableModule,
    MatCardModule,
    MatChipsModule,
    MatFormField,
    MatLabel,
    MatInput,
    MatButtonModule,
    MatPaginatorModule,
  ],

  selector: 'app-exception-list',
  styleUrl: './exception-list.css',
  templateUrl: './exception-list.html',
})
export class ExceptionList {
  private loanApi = inject(LoanApi);
  private exceptionApi = inject(ExceptionApi);

  private store = inject(Store);
  exceptions = this.store.selectSignal(selectExceptions);
  loading = this.store.selectSignal(selectLoading);
  error = this.store.selectSignal(selectError);
  filter = this.store.selectSignal(selectFilter);
  totalCount = this.store.selectSignal(selectTotalCount);
  page = this.store.selectSignal(selectPage);
  pageSize = this.store.selectSignal(selectPageSize);

  // signal for local vars
  loanId = signal<number | null>(null);
  reportedBalance = signal<number | null>(null);
  currentBalance = signal<number | null>(null);
  checkMessage = signal<string | null>('');
  checking = signal<boolean>(false);

  displayedColumns = ['id', 'loanId', 'calculated', 'reported', 'difference', 'status'];

  constructor() {
    this.store.dispatch(
      ExceptionListActions.loadExceptions({
        page: 1,
        pageSize: this.pageSize(),
      }),
    );
  }

  setFilter(status?: 'Open' | 'Resolved') {
    this.store.dispatch(
      ExceptionListActions.loadExceptions({
        page: 1,
        pageSize: this.pageSize(),
        status,
      }),
    );
  }

  formatCents(cents: number): string {
    return new Intl.NumberFormat('en-CA', { style: 'currency', currency: 'CAD' }).format(cents / 100);
  }

  check() {
    if (this.reportedBalance() == null) {
      this.checkMessage.set('Reported balance is missing');
      return;
    }
    if (this.reportedBalance()! < 0) {
      this.checkMessage.set('Reported balance is negative.');
      return;
    }

    if (this.loanId() === null) {
      this.checkMessage.set('Loan id is missing.');
      return;
    }
    this.checking.set(true);
    var convertedReportedBalance = Math.round(100 * this.reportedBalance()!);
    this.exceptionApi.check(this.loanId()!, convertedReportedBalance).subscribe({
      next: (data) => {
        if (data.created) {
          this.checkMessage.set('Exception created.');
          this.store.dispatch(
            loadExceptions({
              status: this.filter(),
              page: 1,
              pageSize: this.pageSize(),
            }),
          );
          this.loanId.set(null);
          this.reportedBalance.set(null);
        } else {
          this.checkMessage.set('Balances match. No exception created.');
        }
        this.checking.set(false);
      },
      error: (e: HttpErrorResponse) => {
        this.checkMessage.set(
          e.status === 404 ? 'Loan not found.' : e.status === 502 ? 'Loan service is unavailable.' : 'Exception creation failure.',
        );
        this.checking.set(false);
      },
    });
  }

  queryBalance() {
    if (this.loanId() === null) {
      this.checkMessage.set('Loan id is missing.');
      return;
    }
    this.checking.set(true);

    this.loanApi
      .getLoanBalanceById(this.loanId()!)
      .pipe(
        finalize(() => {
          this.reportedBalance.set(null);
          this.checking.set(false);
        }),
      )
      .subscribe({
        next: (data) => {
          this.loanId.set(data.loanId);
          this.currentBalance.set(data.balanceCents);

          this.checkMessage.set(null);
        },
        error: (e: HttpErrorResponse) => {
          this.currentBalance.set(null);
          this.checkMessage.set(
            e.status === 404 ? 'Loan not found.' : e.status === 502 ? 'Loan service is unavailable.' : 'Failed to load loan balance',
          );
        },
      });
  }

  onPage(event: PageEvent) {
    this.store.dispatch(
      ExceptionListActions.loadExceptions({
        page: event.pageIndex + 1,
        pageSize: event.pageSize,
        status: this.filter(),
      }),
    );
  }

  onLoanIdChange(id: number | null) {
    this.loanId.set(id);
    this.reportedBalance.set(null);
    this.currentBalance.set(null);
    this.checkMessage.set(null);
  }
}
