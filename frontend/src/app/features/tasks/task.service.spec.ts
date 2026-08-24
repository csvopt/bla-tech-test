import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TaskService } from './task.service';

describe('TaskService', () => {
  it('uses the backend task list endpoint', () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const service = TestBed.inject(TaskService);
    const controller = TestBed.inject(HttpTestingController);
    service.list().subscribe((tasks) => expect(tasks).toEqual([]));
    const request = controller.expectOne('/api/tasks');
    expect(request.request.method).toBe('GET');
    request.flush([]);
    controller.verify();
  });
});
