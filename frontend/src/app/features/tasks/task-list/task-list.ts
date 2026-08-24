import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { apiErrorMessage } from '../../../shared/api-error';
import { TaskForm } from '../task-form/task-form';
import { TaskItem, TaskRequest, statusLabel } from '../task.models';
import { TaskService } from '../task.service';

@Component({
  selector: 'app-task-list',
  imports: [DatePipe, TaskForm],
  templateUrl: './task-list.html',
})
export class TaskList implements OnInit {
  private readonly taskService = inject(TaskService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly tasks = signal<TaskItem[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal('');
  readonly dialogOpen = signal(false);
  readonly selectedTask = signal<TaskItem | null>(null);
  readonly deleteTarget = signal<TaskItem | null>(null);
  readonly label = statusLabel;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set('');
    this.taskService
      .list()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (tasks) => this.tasks.set(tasks),
        error: (error) => this.error.set(apiErrorMessage(error, 'Unable to load tasks.')),
      });
  }

  openCreate(): void {
    this.selectedTask.set(null);
    this.deleteTarget.set(null);
    this.error.set('');
    this.dialogOpen.set(true);
  }

  openEdit(task: TaskItem): void {
    this.selectedTask.set(task);
    this.deleteTarget.set(null);
    this.error.set('');
    this.dialogOpen.set(true);
  }

  askDelete(task: TaskItem): void {
    this.deleteTarget.set(task);
    this.selectedTask.set(null);
    this.error.set('');
    this.dialogOpen.set(true);
  }

  closeDialog(): void {
    if (!this.saving()) {
      this.dialogOpen.set(false);
    }
  }

  save(request: TaskRequest): void {
    this.saving.set(true);
    this.error.set('');
    const selectedTask = this.selectedTask();
    const operation = selectedTask
      ? this.taskService.update(selectedTask.id, request)
      : this.taskService.create(request);

    operation.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (savedTask) => {
        this.tasks.update((tasks) => {
          if (!selectedTask) {
            return [savedTask, ...tasks];
          }

          return tasks.map((task) => (task.id === savedTask.id ? savedTask : task));
        });
        this.dialogOpen.set(false);
      },
      error: (error) => this.error.set(apiErrorMessage(error, 'Unable to save the task.')),
    });
  }

  confirmDelete(): void {
    const target = this.deleteTarget();
    if (!target) {
      return;
    }

    this.saving.set(true);
    this.error.set('');
    this.taskService
      .delete(target.id)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.tasks.update((tasks) => tasks.filter((task) => task.id !== target.id));
          this.dialogOpen.set(false);
        },
        error: (error) => this.error.set(apiErrorMessage(error, 'Unable to delete the task.')),
      });
  }

  isOverdue(task: TaskItem): boolean {
    return (
      task.status !== 'Completed' &&
      !!task.dueDate &&
      new Date(task.dueDate).getTime() < Date.now()
    );
  }

  logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
