import { Injectable, inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, map, of, switchMap } from 'rxjs';
import { ExceptionApi } from '../exception-api';
import * as ExceptionListActions from './exception-list.actions';

@Injectable()
export class ExceptionListEffects {
  private actions$ = inject(Actions);
  private api = inject(ExceptionApi);

  loadExceptions$ = createEffect(() =>
    this.actions$.pipe(
      ofType(ExceptionListActions.loadExceptions),
      switchMap(({ page, pageSize, status }) =>
        this.api.getAll(page, pageSize, status).pipe(
          map((data) => ExceptionListActions.loadExceptionSuccess({ exceptions: data.items, totalCount: data.totalCount })),
          catchError(() => of(ExceptionListActions.loadExceptionsFailure({ error: 'Failed to load exceptions.' }))),
        ),
      ),
    ),
  );
}
