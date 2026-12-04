import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { LoginResponse, OidcSecurityService } from 'angular-auth-oidc-client';
import { of, throwError } from 'rxjs';
import { apiErrorInterceptor } from './api-error.interceptor';

describe('apiErrorInterceptor', () => {
  let httpMock: HttpTestingController;
  let http: HttpClient;
  let oidc: jasmine.SpyObj<OidcSecurityService>;

  function setup(): void {
    oidc = jasmine.createSpyObj<OidcSecurityService>('OidcSecurityService', ['forceRefreshSession']);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiErrorInterceptor])),
        provideHttpClientTesting(),
        { provide: OidcSecurityService, useValue: oidc }
      ]
    });
    httpMock = TestBed.inject(HttpTestingController);
    http = TestBed.inject(HttpClient);
  }

  afterEach(() => httpMock.verify());

  it('làm mới token một lần và gọi lại request /api 401 với token mới', (done) => {
    setup();
    oidc.forceRefreshSession.and.returnValue(
      of({ isAuthenticated: true, accessToken: 'new-token' } as unknown as LoginResponse)
    );

    http.get('/api/admin/dashboard/summary').subscribe({
      next: (body) => {
        expect(body).toEqual({ ok: true });
        done();
      },
      error: () => done.fail('không nên lỗi khi làm mới thành công')
    });

    httpMock
      .expectOne('/api/admin/dashboard/summary')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    const retried = httpMock.expectOne('/api/admin/dashboard/summary');
    expect(retried.request.headers.get('Authorization')).toBe('Bearer new-token');
    expect(oidc.forceRefreshSession).toHaveBeenCalledTimes(1);
    retried.flush({ ok: true });
  });

  it('trả lỗi 401 khi làm mới thất bại (không gọi lại, không lặp redirect)', (done) => {
    setup();
    oidc.forceRefreshSession.and.returnValue(throwError(() => new Error('refresh failed')));

    http.get('/api/admin/dashboard/summary').subscribe({
      next: () => done.fail('phải trả lỗi'),
      error: (err: HttpErrorResponse) => {
        expect(err.status).toBe(401);
        expect(oidc.forceRefreshSession).toHaveBeenCalledTimes(1);
        done();
      }
    });

    httpMock
      .expectOne('/api/admin/dashboard/summary')
      .flush(null, { status: 401, statusText: 'Unauthorized' });
  });

  it('trả lỗi 401 khi làm mới trả về chưa xác thực', (done) => {
    setup();
    oidc.forceRefreshSession.and.returnValue(of({ isAuthenticated: false } as unknown as LoginResponse));

    http.get('/api/admin/dashboard/summary').subscribe({
      next: () => done.fail('phải trả lỗi'),
      error: (err: HttpErrorResponse) => {
        expect(err.status).toBe(401);
        done();
      }
    });

    httpMock
      .expectOne('/api/admin/dashboard/summary')
      .flush(null, { status: 401, statusText: 'Unauthorized' });
  });

  it('không can thiệp lỗi khác 401', (done) => {
    setup();

    http.get('/api/admin/dashboard/summary').subscribe({
      next: () => done.fail('phải trả lỗi'),
      error: (err: HttpErrorResponse) => {
        expect(err.status).toBe(500);
        expect(oidc.forceRefreshSession).not.toHaveBeenCalled();
        done();
      }
    });

    httpMock
      .expectOne('/api/admin/dashboard/summary')
      .flush(null, { status: 500, statusText: 'Server Error' });
  });

  it('bỏ qua 401 với request không thuộc /api', (done) => {
    setup();

    http.get('/assets/config.json').subscribe({
      next: () => done.fail('phải trả lỗi'),
      error: (err: HttpErrorResponse) => {
        expect(err.status).toBe(401);
        expect(oidc.forceRefreshSession).not.toHaveBeenCalled();
        done();
      }
    });

    httpMock
      .expectOne('/assets/config.json')
      .flush(null, { status: 401, statusText: 'Unauthorized' });
  });
});
