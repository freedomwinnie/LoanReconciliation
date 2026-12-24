import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LoanApi } from './loan-api';

describe('LoanApi', () => {
  let api: LoanApi;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(LoanApi);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('Get Loan Balance Test', () => {
    api.getLoanBalanceById(1).subscribe((data) => {
      expect(data.loanId).toBe(1);
      expect(data.balanceCents).toBe(10000);
    });
    const req = httpMock.expectOne('http://localhost:5140/api/loans/1');
    expect(req.request.method).toBe('GET');
    req.flush({ loanId: 1, balanceCents: 10000 });
  });
});
