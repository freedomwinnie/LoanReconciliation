import { createFeatureSelector, createSelector } from '@ngrx/store';
import { ExceptionListState } from './exception-list-reducer';

export const selectExceptionListState = createFeatureSelector<ExceptionListState>('exceptionList');

export const selectExceptions = createSelector(selectExceptionListState, (state) => state.exceptions);

export const selectFilter = createSelector(selectExceptionListState, (state) => state.filter);

export const selectLoading = createSelector(selectExceptionListState, (state) => state.loading);

export const selectError = createSelector(selectExceptionListState, (state) => state.error);

export const selectTotalCount = createSelector(selectExceptionListState, (state) => state.totalCount);

export const selectPage = createSelector(selectExceptionListState, (state) => state.page);

export const selectPageSize = createSelector(selectExceptionListState, (state) => state.pageSize);
