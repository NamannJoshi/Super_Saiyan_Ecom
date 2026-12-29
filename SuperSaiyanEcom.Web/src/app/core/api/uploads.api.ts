import { HttpBackend, HttpClient, HttpEventType } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { filter, map, Observable } from 'rxjs';
import { UploadSignatureDto } from '../models/dtos';

export type UploadEvent = { kind: 'progress'; percent: number } | { kind: 'done'; secureUrl: string };

@Injectable({ providedIn: 'root' })
export class UploadsApi {
  private readonly http = inject(HttpClient);
  // Goes straight to Cloudinary: no interceptors, so no auth cookies, CSRF header or session handling are attached.
  private readonly direct = new HttpClient(inject(HttpBackend));

  signature(): Observable<UploadSignatureDto> {
    return this.http.post<UploadSignatureDto>('/api/uploads/signature', {});
  }

  upload(file: File, sig: UploadSignatureDto): Observable<UploadEvent> {
    const body = new FormData();
    body.append('file', file);
    body.append('api_key', sig.apiKey);
    body.append('timestamp', String(sig.timestamp));
    body.append('folder', sig.folder);
    body.append('allowed_formats', sig.allowedFormats);
    body.append('signature', sig.signature);

    return this.direct
      .post<{ secure_url: string }>(`https://api.cloudinary.com/v1_1/${sig.cloudName}/image/upload`, body, {
        observe: 'events',
        reportProgress: true,
      })
      .pipe(
        map((event): UploadEvent | null => {
          if (event.type === HttpEventType.UploadProgress)
            return { kind: 'progress', percent: event.total ? Math.round((100 * event.loaded) / event.total) : 0 };
          if (event.type === HttpEventType.Response) return { kind: 'done', secureUrl: event.body?.secure_url ?? '' };
          return null;
        }),
        filter((e): e is UploadEvent => e !== null),
      );
  }
}
