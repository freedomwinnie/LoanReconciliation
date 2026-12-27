export interface ExceptionNote {
  id: number;
  exceptionId: number;
  createdAtUtc: string;
  note: string;
  author: string;
  lastModifiedBy: string;
  lastModifiedAtUtc: string;
}
