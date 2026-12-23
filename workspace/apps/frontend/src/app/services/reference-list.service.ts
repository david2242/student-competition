import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { handleBackendResponse, ServerResponse } from '@/app/models/server-response';
import { ReferenceItem, ReferenceListKind } from '@/app/models/reference-item.model';

/** The subject and teacher lists. Reading is open to every role; changes are admin-only on the server. */
@Injectable({ providedIn: 'root' })
export class ReferenceListService {
  private http = inject(HttpClient);
  private apiUrl = environment.apiUrl;

  /** In Hungarian alphabetical order (sorted by the server); archived entries only when asked for. */
  getAll(kind: ReferenceListKind, includeArchived = false): Observable<ReferenceItem[]> {
    const params = new HttpParams().set('includeArchived', includeArchived);
    return this.http.get<ServerResponse<ReferenceItem[]>>(`${this.apiUrl}/${kind}`, { params })
      .pipe(handleBackendResponse());
  }

  add(kind: ReferenceListKind, name: string): Observable<ReferenceItem> {
    return this.http.post<ServerResponse<ReferenceItem>>(`${this.apiUrl}/${kind}`, { name })
      .pipe(handleBackendResponse());
  }

  rename(kind: ReferenceListKind, id: number, name: string): Observable<ReferenceItem> {
    return this.http.put<ServerResponse<ReferenceItem>>(`${this.apiUrl}/${kind}/${id}`, { name })
      .pipe(handleBackendResponse());
  }

  archive(kind: ReferenceListKind, id: number): Observable<ReferenceItem> {
    return this.http.post<ServerResponse<ReferenceItem>>(`${this.apiUrl}/${kind}/${id}/archive`, {})
      .pipe(handleBackendResponse());
  }

  restore(kind: ReferenceListKind, id: number): Observable<ReferenceItem> {
    return this.http.post<ServerResponse<ReferenceItem>>(`${this.apiUrl}/${kind}/${id}/restore`, {})
      .pipe(handleBackendResponse());
  }
}
