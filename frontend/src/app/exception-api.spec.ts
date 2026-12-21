import { TestBed } from "@angular/core/testing";
import { provideHttpClient } from "@angular/common/http";
import { HttpTestingController, provideHttpClientTesting } from "@angular/common/http/testing";
import { ExceptionApi } from "./exception-api";

describe('ExceptionApi', () => {
    let api: ExceptionApi;
    let httpMock: HttpTestingController;

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [provideHttpClient(), provideHttpClientTesting()]
        });
        api = TestBed.inject(ExceptionApi);
        httpMock = TestBed.inject(HttpTestingController);
    });

    afterEach(() => {
        httpMock.verify();
    })

    it('getAll with status sends query parameter', () => {
        api.getAll('Open').subscribe(data => {
            expect(data.length).toBe(1);
        })
        const req = httpMock.expectOne('http://localhost:5140/api/exceptions?status=Open');
        expect(req.request.method).toBe('GET');
        req.flush([{ id: 2 }]);
    });

    it('getById Test', () => {
        api.getById(2).subscribe(data => {
            expect(data.id).toBe(2);
            expect(data.status).toBe('Open');
        })
        const req = httpMock.expectOne('http://localhost:5140/api/exceptions/2');
        expect(req.request.method).toBe('GET');
        req.flush({ id: 2, status: 'Open' })
    })

    it('Reopen Test', ()=>{
        const note = 'Testing';
        api.reopen(3, note).subscribe(data =>{
            expect(data.id).toBe(3);
            expect(data.status).toBe('Open');
            expect(data.reopenedNote).toBe('Testing');
        })
        const req = httpMock.expectOne('http://localhost:5140/api/exceptions/3/reopen');
        expect(req.request.method).toBe('POST');
        expect(req.request.body).toEqual({note:'Testing'})
        req.flush({id:3, status:'Open',reopenedNote:'Testing'});
    })

    it('Resolve Test', () => {
        const note = 'Testing'
        api.resolve(2, note).subscribe(data => {
            expect(data.id).toBe(2);
            expect(data.status).toBe('Resolved');
            expect(data.resolutionNote).toBe('Testing');
        })
        const req = httpMock.expectOne('http://localhost:5140/api/exceptions/2/resolve');
        expect(req.request.method).toBe('POST');
        expect(req.request.body).toEqual({note:'Testing'})
        req.flush({ id: 2, status: 'Resolved', resolutionNote: 'Testing' })
    })



})