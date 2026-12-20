import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ExceptionList } from './exception-list';
import { provideMockStore } from '@ngrx/store/testing';
import { initialState } from '../store/exception-list-reducer'

describe('ExceptionList', () => {
  let component: ExceptionList;
  let fixture: ComponentFixture<ExceptionList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExceptionList],
      providers: [provideRouter([]),
      provideMockStore({ initialState: { exceptionList: initialState } })
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ExceptionList);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
