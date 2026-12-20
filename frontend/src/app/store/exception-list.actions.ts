import { createAction, props } from '@ngrx/store';
import { ReconciliationException } from '../reconciliation-exception';

export const loadExceptions = createAction(
    '[Exception List] Load',
    props<{ status?: 'Open' | 'Resolved' }>()
);

export const loadExceptionSuccess = createAction(
    '[Exception List] Load Success',
    props<{ exceptions: ReconciliationException[] }>()
)

export const loadExceptionsFailure = createAction(
    '[Exception List] Load Success',
    props<{ error: string }>()
)