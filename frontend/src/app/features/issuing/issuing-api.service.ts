import { HttpClient, HttpHeaders } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateIssuingTopUpRequest, IssuingBalance, IssuingTopUp } from './issuing.models';

@Injectable({ providedIn: 'root' })
export class IssuingApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/issuing'; // proxied to http://localhost:5000 (proxy.conf.json)

  getBalance(): Observable<IssuingBalance> {
    return this.http.get<IssuingBalance>(`${this.baseUrl}/balance`);
  }

  listTopUps(): Observable<IssuingTopUp[]> {
    return this.http.get<IssuingTopUp[]>(`${this.baseUrl}/topups`);
  }

  /**
   * The same idempotencyKey must be reused when retrying the same submit,
   * so a double click or a network retry never funds the balance twice.
   */
  createTopUp(request: CreateIssuingTopUpRequest, idempotencyKey: string): Observable<IssuingTopUp> {
    const headers = new HttpHeaders({ 'Idempotency-Key': idempotencyKey });
    return this.http.post<IssuingTopUp>(`${this.baseUrl}/topups`, request, { headers });
  }

  refreshTopUp(id: string): Observable<IssuingTopUp> {
    return this.http.post<IssuingTopUp>(`${this.baseUrl}/topups/${id}/refresh`, null);
  }
}
