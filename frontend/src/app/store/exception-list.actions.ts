import { createAction, props } from '@ngrx/store';
import { ReconciliationException } from '../reconciliation-exception';

export const loadExceptions = createAction(
  '[Exception List] Load',
  props<{ page: number; pageSize: number; status?: 'Open' | 'Resolved' }>(),
);

export const loadExceptionSuccess = createAction(
  '[Exception List] Load Success',
  props<{ totalCount: number; exceptions: ReconciliationException[] }>(),
);

export const loadExceptionsFailure = createAction('[Exception List] Load Failure', props<{ error: string }>());
