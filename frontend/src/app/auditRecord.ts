export interface AuditRecord {
  id: number;
  exceptionId: number;
  action: 'Resolved' | 'Reopened';
  createdAtUtc: string;
  note: string;
}
