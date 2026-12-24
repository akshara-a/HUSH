import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  CountryOption,
  SupportCatalogueResponse,
  SupportChatRequest,
  SupportChatResponse
} from '../models/hush.models';

@Injectable({ providedIn: 'root' })
export class SupportApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/support';

  getCountries(): Observable<CountryOption[]> {
    return this.http.get<CountryOption[]>(`${this.baseUrl}/countries`);
  }

  getResources(countryCode: string): Observable<SupportCatalogueResponse> {
    const params = new HttpParams().set('country', countryCode || 'GLOBAL');
    return this.http.get<SupportCatalogueResponse>(`${this.baseUrl}/resources`, { params });
  }

  sendChatMessage(payload: SupportChatRequest): Observable<SupportChatResponse> {
    return this.http.post<SupportChatResponse>(`${this.baseUrl}/chat`, payload);
  }
}
