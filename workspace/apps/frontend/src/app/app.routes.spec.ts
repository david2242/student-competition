import { appRoutes } from './app.routes';
import { adminGuard } from '@/app/guards/admin.guard';
import { MasterDataComponent } from '@/app/components/pages/master-data/master-data.component';

describe('appRoutes', () => {
  it('lets only admins reach the master data page', () => {
    const route = appRoutes.find(r => r.path === 'admin/master-data');

    expect(route?.component).toBe(MasterDataComponent);
    expect(route?.canActivate).toContain(adminGuard);
  });
});
