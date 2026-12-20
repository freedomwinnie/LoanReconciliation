import { createReducer, on } from "@ngrx/store";
import { ReconciliationException } from "../reconciliation-exception";
import * as ExceptionListAction from './exception-list.actions'

export interface ExceptionListState {
    exceptions: ReconciliationException[];
    filter: 'Open' | 'Resolved' | undefined;
    loading: boolean;
    error: string | null;
}

export const initialState: ExceptionListState = {
    exceptions: [],
    filter: undefined,
    loading: false,
    error: null,
}

export const exceptionListReducer = createReducer(
    initialState,
    on(ExceptionListAction.loadExceptions, (state, { status }) => ({
        ...state,
        filter: status,
        loading: true,
        error: null,
    })),
    on(ExceptionListAction.loadExceptionSuccess, (state, { exceptions }) => ({
        ...state,
        exceptions,
        loading: false,
    })),
    on(ExceptionListAction.loadExceptionsFailure, (state, { error }) => ({
        ...state,
        error,
        loading: false,
    }))

)