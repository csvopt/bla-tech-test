import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { TaskItem, TaskRequest } from './task.models';
@Injectable({ providedIn: 'root' })
export class TaskService {
  private readonly http = inject(HttpClient);
  list(): Observable<TaskItem[]> {
    return this.http.get<TaskItem[]>('/api/tasks');
  }
  create(r: TaskRequest): Observable<TaskItem> {
    return this.http.post<TaskItem>('/api/tasks', r);
  }
  update(id: string, r: TaskRequest): Observable<TaskItem> {
    return this.http.put<TaskItem>(`/api/tasks/${id}`, r);
  }
  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/tasks/${id}`);
  }
}
