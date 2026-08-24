import { Component, effect, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TASK_STATUSES, TaskItem, TaskRequest, TaskStatus, statusLabel } from '../task.models';

@Component({
  selector: 'app-task-form',
  imports: [ReactiveFormsModule],
  templateUrl: './task-form.html',
})
export class TaskForm {
  readonly task = input<TaskItem | null>(null);
  readonly saving = input(false);
  readonly error = input('');
  readonly saved = output<TaskRequest>();
  readonly cancelled = output<void>();
  readonly statuses = TASK_STATUSES;
  readonly label = statusLabel;
  readonly form = new FormGroup({
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(200)],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(2000)],
    }),
    status: new FormControl<TaskStatus>('Pending', { nonNullable: true }),
    dueDate: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    effect(() => {
      const task = this.task();
      if (task) {
        this.form.reset({
          title: task.title,
          description: task.description ?? '',
          status: task.status,
          dueDate: task.dueDate?.slice(0, 16) ?? '',
        });
        return;
      }

      this.form.reset({ title: '', description: '', status: 'Pending', dueDate: '' });
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saved.emit({
      title: value.title.trim(),
      description: value.description.trim() || null,
      status: value.status,
      dueDate: value.dueDate ? new Date(value.dueDate).toISOString() : null,
    });
  }
}
