import { Injectable, inject } from "@angular/core";
import { Actions, createEffect, ofType } from "@ngrx/effects";
import { catchError, map, of, switchMap } from "rxjs";
import { ExceptionApi } from "../exception-api";
import * as ExceptionListActions from './exception-list.actions'

@Injectable()
export class ExceptionListEffects {
    private actions$ = inject(Actions);
    private api = inject(ExceptionApi);

    loadExceptions$ = createEffect(() =>
        this.actions$.pipe(
            ofType(ExceptionListActions.loadExceptions),
            switchMap(({ status }) =>
                this.api.getAll(status).pipe(
                    map((exceptions) => ExceptionListActions.loadExceptionSuccess({ exceptions })),
                    catchError(() => of(ExceptionListActions.loadExceptionsFailure({ error: 'Failed to load exceptions.' })))
                ))
        ))
}