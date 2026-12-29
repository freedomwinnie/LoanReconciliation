import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ExceptionApi } from './exception-api';

describe('ExceptionApi', () => {
  let api: ExceptionApi;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(ExceptionApi);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('getAll with status sends query parameter', () => {
    api.getAll(1, 5, 'Open').subscribe((data) => {
      expect(data.items.length).toBe(1);
    });
    const req = httpMock.expectOne('http://localhost:5140/api/exceptions?status=Open&page=1&pageSize=5');
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [
        {
          id: 1,
          loanId: 101,
          calculatedBalanceCents: 1191980,
          reportedBalanceCents: 1196000,
          differenceCents: 4020,
          status: 'Open',
          createdAtUtc: '2026-12-15T09:00:00Z',
          resolvedAtUtc: null,
          resolutionNote: null,
          reopenedAtUtc: null,
          reopenedNote: null,
        },
      ],
      totalCount: 1,
      page: 1,
      pageSize: 5,
    });
  });

  it('getById Test', () => {
    api.getById(2).subscribe((data) => {
      expect(data.id).toBe(2);
      expect(data.status).toBe('Open');
    });
    const req = httpMock.expectOne('http://localhost:5140/api/exceptions/2');
    expect(req.request.method).toBe('GET');
    req.flush({ id: 2, status: 'Open' });
  });

  it('Reopen Test', () => {
    const note = 'Testing';
    api.reopen(3, note, 0).subscribe((data) => {
      expect(data.id).toBe(3);
      expect(data.status).toBe('Open');
      expect(data.reopenedNote).toBe('Testing');
    });
    const req = httpMock.expectOne('http://localhost:5140/api/exceptions/3/reopen');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ note: 'Testing', version: 0 });
    req.flush({ id: 3, status: 'Open', reopenedNote: 'Testing' });
  });

  it('Resolve Test', () => {
    const note = 'Testing';
    api.resolve(2, note, 0).subscribe((data) => {
      expect(data.id).toBe(2);
      expect(data.status).toBe('Resolved');
      expect(data.resolutionNote).toBe('Testing');
    });
    const req = httpMock.expectOne('http://localhost:5140/api/exceptions/2/resolve');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ note: 'Testing', version: 0 });
    req.flush({ id: 2, status: 'Resolved', resolutionNote: 'Testing' });
  });

  it('Check test', () => {
    const reportedBalCents = 12000;
    api.check(1, reportedBalCents).subscribe((data) => {
      expect(data.created).toBe(true);
    });
    const req = httpMock.expectOne('http://localhost:5140/api/exceptions/check');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ loanId: 1, reportedBalanceCents: 12000 });
    req.flush({ created: true });
  });

  it('Check Audit Test', () => {
    api.checkAuditByExceptionId(3).subscribe((data) => {
      expect(data.length).toBe(1);
      expect(data[0].action).toBe('Resolved');
    });
    const req = httpMock.expectOne('http://localhost:5140/api/exceptions/3/audit');
    expect(req.request.method).toBe('GET');
    req.flush([{ id: 1, action: 'Resolved', exceptionId: 1 }]);
  });

  it('Get Notes Test', () => {
    api.getNotes(3).subscribe((data) => {
      expect(data.length).toBe(1);
      expect(data[0].exceptionId).toBe(2);
    });

    const req = httpMock.expectOne('http://localhost:5140/api/exceptions/3/notes');
    expect(req.request.method).toBe('GET');
    req.flush([{ id: 1, exceptionId: 2 }]);
  });

  it('Add Note Test', () => {
    const note = 'Test';
    api.postNotes(1, note).subscribe((data) => {
      expect(data.created).toBe(true);
    });

    const req = httpMock.expectOne('http://localhost:5140/api/exceptions/1/notes');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ note: 'Test' });
    req.flush({ created: true });
  });

  it('Delete Note Test', () => {
    let deleted = false;
    api.deleteNotes(1, 1).subscribe(() => {
      deleted = true;
    });

    const req = httpMock.expectOne('http://localhost:5140/api/exceptions/1/notes/1');
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
    expect(deleted).toBe(true);
  });
});
