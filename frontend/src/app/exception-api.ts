import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ReconciliationException } from './reconciliation-exception';
import { environment } from '../environments/environment';
import { CheckLoanResponse } from './checkLoanResponse';
import { PagedResponse } from './pagedResponse';
import { AuditRecord } from './auditRecord';
import { PostNoteResponse } from './postNoteResponse';
import { ExceptionNote } from './exceptionNote';
@Injectable({ providedIn: 'root' })
export class ExceptionApi {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiBaseUrl}/exceptions`;

  getAll(page: number, pageSize: number, status?: 'Open' | 'Resolved'): Observable<PagedResponse<ReconciliationException>> {
    let params = new HttpParams();

    if (status) {
      params = params.set('status', status);
    }

    params = params.set('page', page);
    params = params.set('pageSize', pageSize);

    return this.http.get<PagedResponse<ReconciliationException>>(this.baseUrl, { params });
  }

  getById(id: number): Observable<ReconciliationException> {
    return this.http.get<ReconciliationException>(`${this.baseUrl}/${id}`);
  }

  resolve(id: number, note: string, version: number): Observable<ReconciliationException> {
    return this.http.post<ReconciliationException>(`${this.baseUrl}/${id}/resolve`, { note: note, version: version });
  }

  reopen(id: number, note: string, version: number): Observable<ReconciliationException> {
    return this.http.post<ReconciliationException>(`${this.baseUrl}/${id}/reopen`, { note: note, version: version });
  }

  check(loanId: number, reportedBalanceCents: number): Observable<CheckLoanResponse> {
    return this.http.post<CheckLoanResponse>(`${this.baseUrl}/check`, { loanId: loanId, reportedBalanceCents: reportedBalanceCents });
  }

  checkAuditByExceptionId(exceptionId: number): Observable<AuditRecord[]> {
    return this.http.get<AuditRecord[]>(`${this.baseUrl}/${exceptionId}/audit`);
  }

  getNotes(exceptionId: number): Observable<ExceptionNote[]> {
    return this.http.get<ExceptionNote[]>(`${this.baseUrl}/${exceptionId}/notes`);
  }

  postNotes(exceptionId: number, note: string): Observable<PostNoteResponse> {
    return this.http.post<PostNoteResponse>(`${this.baseUrl}/${exceptionId}/notes`, { note: note });
  }

  deleteNotes(exceptionId: number, noteId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${exceptionId}/notes/${noteId}`);
  }

  patchNotes(exceptionId: number, noteId: number, note: string): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${exceptionId}/notes/${noteId}`, { note: note });
  }
}
