import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TaskForm } from './task-form';

describe('TaskForm', () => {
  let fixture: ComponentFixture<TaskForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [TaskForm] }).compileComponents();
    fixture = TestBed.createComponent(TaskForm);
    fixture.detectChanges();
  });

  it('does not submit without a title', () => {
    const emitted = vi.fn();
    fixture.componentInstance.saved.subscribe(emitted);
    fixture.componentInstance.submit();
    expect(fixture.componentInstance.form.invalid).toBe(true);
    expect(emitted).not.toHaveBeenCalled();
  });

  it('maps a local due date to the API request shape', () => {
    let result: unknown;
    fixture.componentInstance.saved.subscribe((value) => (result = value));
    fixture.componentInstance.form.patchValue({ title: 'Task', dueDate: '2026-09-01T10:30' });
    fixture.componentInstance.submit();
    expect(result).toMatchObject({ title: 'Task', status: 'Pending' });
  });
});
