import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ExceptionDetails } from './exception-details';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
describe('ExceptionDetails', () => {
  let component: ExceptionDetails;
  let fixture: ComponentFixture<ExceptionDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExceptionDetails],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    fixture = TestBed.createComponent(ExceptionDetails);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
