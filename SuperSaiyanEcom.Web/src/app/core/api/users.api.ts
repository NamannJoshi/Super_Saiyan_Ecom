import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { UserReadDto, UserWriteDto } from '../models/dtos';

@Injectable({ providedIn: 'root' })
export class UsersApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/users';

  /** Admin. */
  list(): Observable<UserReadDto[]> {
    return this.http.get<UserReadDto[]>(this.base);
  }

  /** Admin. Password required. */
  create(payload: UserWriteDto): Observable<void> {
    return this.http.post<void>(this.base, payload);
  }

  /** Self or admin. An empty password keeps the current one. */
  update(id: string, payload: UserWriteDto): Observable<void> {
    return this.http.put<void>(`${this.base}/${id}`, payload);
  }

  /** Admin. */
  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
