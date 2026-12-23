import { HttpClient, HttpParams } from "@angular/common/http";
import {inject, Injectable} from '@angular/core'
import {Observable} from 'rxjs'
import { Loan } from "./loan";
import { environment } from "../environments/environment.development";

@Injectable({providedIn:'root'})
export class LoanApi{
    private http = inject(HttpClient);
    private baseUrl = `${environment.apiBaseUrl}/loans`;

    getLoanBalanceById(id:number): Observable<Loan>{
        return this.http.get<Loan>(`${this.baseUrl}/${id}`);
    }
}