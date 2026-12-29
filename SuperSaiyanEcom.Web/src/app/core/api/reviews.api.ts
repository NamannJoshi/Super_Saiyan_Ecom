import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ReviewReadDto, ReviewWriteDto } from '../models/dtos';

@Injectable({ providedIn: 'root' })
export class ReviewsApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/reviews';

  /** Newest first. */
  forProduct(productId: string): Observable<ReviewReadDto[]> {
    return this.http.get<ReviewReadDto[]>(this.base, { params: new HttpParams().set('productId', productId) });
  }

  create(payload: ReviewWriteDto): Observable<void> {
    return this.http.post<void>(this.base, payload);
  }

  update(id: string, payload: ReviewWriteDto): Observable<void> {
    return this.http.put<void>(`${this.base}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
