import { HttpClient, HttpParams } from "@angular/common/http";
import { inject, Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { ReconciliationException } from "./reconciliation-exception";

@Injectable({ providedIn: 'root' })
export class ExceptionApi {
    private http = inject(HttpClient);
    private baseUrl = 'http://localhost:5140/api/exceptions';

    getAll(status?: 'Open' | 'Resolved'): Observable<ReconciliationException[]> {
        let params = new HttpParams();

        if (status) {
            params = params.set('status', status);
        }
        return this.http.get<ReconciliationException[]>(this.baseUrl, { params });
    }

    getById(id: number): Observable<ReconciliationException> {

        return this.http.get<ReconciliationException>(`${this.baseUrl}/${id}`);
    }

    resolve(id: number, note: string): Observable<ReconciliationException> {
        return this.http.post<ReconciliationException>(`${this.baseUrl}/${id}/resolve`, { note: note });
    }

    reopen(id: number, note:string): Observable<ReconciliationException>{
        return this.http.post<ReconciliationException>(`${this.baseUrl}/${id}/reopen`, { note: note })
    }
}