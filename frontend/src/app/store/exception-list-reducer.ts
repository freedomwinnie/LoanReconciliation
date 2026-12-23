import { createReducer, on } from '@ngrx/store';
import { ReconciliationException } from '../reconciliation-exception';
import * as ExceptionListAction from './exception-list.actions';

export interface ExceptionListState {
  exceptions: ReconciliationException[];
  filter: 'Open' | 'Resolved' | undefined;
  loading: boolean;
  error: string | null;
  totalCount: number;
  page: number;
  pageSize: number;
}

export const initialState: ExceptionListState = {
  exceptions: [],
  filter: undefined,
  loading: false,
  error: null,
  totalCount: 0,
  page: 1,
  pageSize: 10,
};

export const exceptionListReducer = createReducer(
  initialState,
  on(ExceptionListAction.loadExceptions, (state, { status, page, pageSize }) => ({
    ...state,
    page,
    pageSize,
    filter: status,
    loading: true,
    error: null,
  })),
  on(ExceptionListAction.loadExceptionSuccess, (state, { exceptions, totalCount }) => ({
    ...state,
    totalCount,
    exceptions,
    loading: false,
  })),
  on(ExceptionListAction.loadExceptionsFailure, (state, { error }) => ({
    ...state,
    error,
    loading: false,
  })),
);
