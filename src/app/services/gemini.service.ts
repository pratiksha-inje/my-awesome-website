import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class GeminiService {
  constructor(private readonly http: HttpClient) {}

  ask(prompt: string, userId: number): Observable<{ reply: string }> {
    return this.http.post<{ reply: string }>('/api/ask-gemini', { prompt, userId });
  }
}
