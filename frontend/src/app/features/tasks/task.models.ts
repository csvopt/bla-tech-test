export const TASK_STATUSES = ['Pending', 'InProgress', 'Completed'] as const;
export type TaskStatus = (typeof TASK_STATUSES)[number];
export interface TaskItem {
  id: string;
  title: string;
  description: string | null;
  status: TaskStatus;
  dueDate: string | null;
}
export interface TaskRequest {
  title: string;
  description: string | null;
  status: TaskStatus;
  dueDate: string | null;
}
export function statusLabel(status: TaskStatus) {
  return status === 'InProgress' ? 'In progress' : status;
}
