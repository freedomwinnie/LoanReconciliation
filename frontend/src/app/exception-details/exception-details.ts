import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { ExceptionApi } from '../exception-api';
import { ExceptionNote } from '../exceptionNote';
import { ReconciliationException } from '../reconciliation-exception';
import { DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuditRecord } from '../auditRecord';
import { MatTable, MatColumnDef, MatHeaderCell, MatHeaderCellDef, MatCell, MatCellDef } from '@angular/material/table';
import { MatTableModule } from '@angular/material/table';

@Component({
  imports: [
    FormsModule,
    RouterLink,
    DatePipe,
    MatButtonModule,
    MatCardModule,
    MatChipsModule,
    MatFormFieldModule,
    MatInputModule,
    MatTable,
    MatColumnDef,
    MatHeaderCell,
    MatHeaderCellDef,
    MatCell,
    MatCellDef,
    MatTableModule,
  ],
  selector: 'app-exception-details',
  styleUrl: './exception-details.css',
  templateUrl: './exception-details.html',
})
export class ExceptionDetails {
  private api = inject(ExceptionApi);
  private router = inject(ActivatedRoute);

  exception = signal<ReconciliationException | null>(null);
  loading = signal(false);
  error = signal<string | null>(null);
  resolutionNote = signal('');
  reopenNote = signal('');
  submitting = signal(false);
  auditRecords = signal<AuditRecord[]>([]);
  exceptionNotes = signal<ExceptionNote[] | null>(null);
  noteMessage = signal<string | null>(null);
  noteText = signal<string | null>(null);
  role = signal<string | null>(null);
  actor = signal<string | null>(null);

  // Audit record fields
  auditDisplayedColumns = ['id', 'exceptionId', 'createdAtUtc', 'note', 'actor', 'status'];
  noteDisplayColumns = ['id', 'exceptionId', 'createdAtUtc', 'note', 'actions'];

  constructor() {
    const id = Number(this.router.snapshot.paramMap.get('id'));
    this.load(id);
  }

  formatCents(cents: number): string {
    return new Intl.NumberFormat('en-CA', { style: 'currency', currency: 'CAD' }).format(cents / 100);
  }

  getNotes() {
    const current = this.exception();
    if (!current) return;

    const exceptionId = current.id;

    this.error.set(null);
    this.api.getNotes(exceptionId).subscribe({
      next: (data) => {
        this.exceptionNotes.set(data);
        this.role.set(localStorage.getItem('role'));
      },
      error: (e: HttpErrorResponse) => {
        if (e.status === 404) {
          this.error.set('The note is not found.');
        } else {
          this.error.set('Failed to get the note');
        }
      },
    });
  }

  postNotes() {
    const current = this.exception();
    if (!current) return;

    const exceptionId = current.id;

    const note = this.noteText()?.trim();

    if (!note) {
      this.error.set('Note is required');
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    this.api.postNotes(exceptionId, note).subscribe({
      next: (data) => {
        if (data.created) {
          this.noteMessage.set('Note created');
          this.noteText.set('');
          this.getNotes();
        }
        this.submitting.set(false);
      },
      error: (e: HttpErrorResponse) => {
        if (e.status === 404) {
          this.error.set('The Exception is not found.');
        } else {
          this.error.set('Failed to post the note');
        }
        this.submitting.set(false);
      },
    });
  }

  deleteNotes(noteId: number) {
    if (!confirm('Delete this note?')) return;
    const current = this.exception();
    if (!current) return;

    const exceptionId = current.id;

    if (!noteId) {
      return;
    }

    this.error.set(null);
    this.submitting.set(true);

    this.api.deleteNotes(exceptionId, noteId).subscribe({
      next: () => {
        this.noteMessage.set('Note is deleted');
        this.getNotes();
        this.submitting.set(false);
      },
      error: (e: HttpErrorResponse) => {
        if (e.status === 404) {
          this.error.set('The Exception is not found.');
        } else {
          this.error.set('Failed to delete the note');
        }
        this.submitting.set(false);
      },
    });
  }

  reopen() {
    const current = this.exception();
    if (!current) return;

    const reopenNote = this.reopenNote().trim();

    if (!reopenNote) {
      this.error.set('Reopen note is required');
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.api.reopen(current.id, reopenNote).subscribe({
      next: (data) => {
        this.exception.set(data);
        this.submitting.set(false);
        this.reopenNote.set('');
        this.checkAuditByExceptionId();
        this.actor.set(localStorage.getItem('username'));
      },
      error: (e: HttpErrorResponse) => {
        if (e.status === 409) {
          this.error.set('This exception is already open.');
        } else {
          this.error.set('Failed to reopen the exception.');
        }
        this.submitting.set(false);
      },
    });
  }

  resolve() {
    const current = this.exception();
    if (!current) return;

    const resolutionNote = this.resolutionNote().trim();
    if (!resolutionNote) {
      this.error.set('Resolution note is required.');
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.api.resolve(current.id, resolutionNote).subscribe({
      next: (data) => {
        this.exception.set(data);
        this.submitting.set(false);
        this.resolutionNote.set('');
        this.checkAuditByExceptionId();
        this.actor.set(localStorage.getItem('username'));
      },
      error: (e: HttpErrorResponse) => {
        if (e.status === 409) {
          this.error.set('The exception has already been resolved.');
        } else {
          this.error.set('Failed to resolve the exception');
        }
        this.submitting.set(false);
      },
    });
  }

  checkAuditByExceptionId() {
    const current = this.exception();
    if (!current) return;

    this.error.set(null);

    this.api.checkAuditByExceptionId(current.id).subscribe({
      next: (data) => {
        this.auditRecords.set(data);
      },
      error: (e: HttpErrorResponse) => {
        if (e.status === 404) {
          this.error.set('The audit is not found.');
        } else {
          this.error.set('Failed to get the audit');
        }
      },
    });
  }

  private load(id: number) {
    this.loading.set(true);
    this.api.getById(id).subscribe({
      next: (data) => {
        this.exception.set(data);
        this.loading.set(false);
        this.checkAuditByExceptionId();
        this.getNotes();
      },
      error: (e: HttpErrorResponse) => {
        if (e.status === 404) {
          this.error.set('Exception not found.');
        } else {
          this.error.set('Failed to load exception.');
        }
        this.loading.set(false);
      },
    });
  }
}
