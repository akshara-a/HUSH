import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  AddReactionResponse,
  LetterSummary,
  PagedLettersResponse,
  ReactionKey,
  SubmitLetterRequest,
  SubmitLetterResponse
} from '../models/hush.models';

const TOKENS_STORAGE_KEY = 'hush_own_letter_tokens_v1';

@Injectable({ providedIn: 'root' })
export class LettersApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/letters';
  private lastSubmission: SubmitLetterResponse | null = null;

  submitLetter(payload: SubmitLetterRequest): Observable<SubmitLetterResponse> {
    return this.http.post<SubmitLetterResponse>(this.baseUrl, payload);
  }

  getLetters(theme = 'all', page = 1, pageSize = 12): Observable<PagedLettersResponse> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (theme && theme !== 'all') {
      params = params.set('theme', theme);
    }

    return this.http.get<PagedLettersResponse>(this.baseUrl, { params });
  }

  getLetterById(id: string): Observable<LetterSummary> {
    return this.http.get<LetterSummary>(`${this.baseUrl}/${encodeURIComponent(id)}`);
  }

  addReaction(letterId: string, reactionType: ReactionKey): Observable<AddReactionResponse> {
    return this.http.post<AddReactionResponse>(
      `${this.baseUrl}/${encodeURIComponent(letterId)}/reactions`,
      { reactionType }
    );
  }

  deleteLetter(letterId: string, deletionToken: string): Observable<void> {
    const headers = new HttpHeaders({ 'X-Deletion-Token': deletionToken });
    return this.http.delete<void>(`${this.baseUrl}/${encodeURIComponent(letterId)}`, { headers });
  }

  setLastSubmission(result: SubmitLetterResponse): void {
    this.lastSubmission = result;
    if (result.deletionToken) {
      this.saveDeletionToken(result.id, result.deletionToken);
    }
  }

  getLastSubmission(): SubmitLetterResponse | null {
    return this.lastSubmission;
  }

  clearLastSubmission(): void {
    this.lastSubmission = null;
  }

  getDeletionToken(letterId: string): string | null {
    try {
      const raw = localStorage.getItem(TOKENS_STORAGE_KEY);
      if (!raw) return null;
      const map = JSON.parse(raw) as Record<string, string>;
      return map[letterId] ?? null;
    } catch {
      return null;
    }
  }

  removeDeletionToken(letterId: string): void {
    try {
      const raw = localStorage.getItem(TOKENS_STORAGE_KEY);
      if (!raw) return;
      const map = JSON.parse(raw) as Record<string, string>;
      delete map[letterId];
      localStorage.setItem(TOKENS_STORAGE_KEY, JSON.stringify(map));
    } catch {
      // Ignore storage errors gracefully
    }
  }

  private saveDeletionToken(letterId: string, token: string): void {
    try {
      const raw = localStorage.getItem(TOKENS_STORAGE_KEY);
      const map = raw ? (JSON.parse(raw) as Record<string, string>) : {};
      map[letterId] = token;
      localStorage.setItem(TOKENS_STORAGE_KEY, JSON.stringify(map));
    } catch {
      // Ignore storage errors gracefully
    }
  }
}
