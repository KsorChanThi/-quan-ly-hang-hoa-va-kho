import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth-guard';

// --- LAYOUTS ---
import { AuthComponent } from './layouts/auth/auth';
import { AdminComponent } from './layouts/admin/admin';

// --- PAGES ---
import { LoginComponent } from './pages/login/login';
import { DoiMatKhauComponent } from './pages/login/doi-mat-khau';

import { ProductsComponent } from './pages/products/products';
import { CategoriesComponent } from './pages/categories/categories';
import { ImportComponent } from './pages/import/import';
import { ExportComponent } from './pages/export/export';
import { SuppliersComponent } from './pages/suppliers/suppliers';

import { SettingsComponent } from './pages/settings/settings';

export const routes: Routes = [
  // 1. Luồng chưa đăng nhập (Auth Layout)
  {
    path: '',
    component: AuthComponent,
    children: [
      { path: 'login', component: LoginComponent },
      { path: 'doi-mat-khau', component: DoiMatKhauComponent, canActivate: [authGuard], data: { doiMatKhau: true } },
      { path: '', redirectTo: 'login', pathMatch: 'full' }
    ]
  },
  
  // 2. Luồng đã đăng nhập (Admin Layout)
  {
    path: 'admin',
    component: AdminComponent,
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    children: [
      { path: 'dashboard', loadComponent: () => import('./pages/dashboard/dashboard').then(m => m.DashboardComponent) },
      { path: 'products', component: ProductsComponent },
      { path: 'categories', component: CategoriesComponent },
      { path: 'units', loadComponent: () => import('./pages/categories/units').then(module => module.DonViTinhComponent) },
      { path: 'import', component: ImportComponent },
      { path: 'export', component: ExportComponent },
      { path: 'inventory', pathMatch: 'full', loadComponent: () => import('./pages/inventory/inventory').then(m => m.InventoryComponent) },
      { path: 'inventory/alerts', data: { manHinh: 'canhBao' }, loadComponent: () => import('./pages/inventory/inventory').then(m => m.InventoryComponent) },
      { path: 'inventory/history', data: { manHinh: 'lichSu' }, loadComponent: () => import('./pages/inventory/inventory').then(m => m.InventoryComponent) },
      { path: 'inventory/:productId', data: { manHinh: 'chiTiet' }, loadComponent: () => import('./pages/inventory/inventory').then(m => m.InventoryComponent) },
      { path: 'suppliers', component: SuppliersComponent },
      { path: 'reports', pathMatch: 'full', redirectTo: 'reports/imports' },
      ...(['imports', 'exports', 'inventory', 'stock-movements'] as const).map(loai => ({
        path: 'reports/' + loai, data: { quanLyBaoCao: true, loai },
        loadComponent: () => import('./pages/reports/reports').then(m => m.ReportsComponent)
      })),
      { path: 'settings', component: SettingsComponent },
      { path: 'tai-khoan', data: { chiAdmin: true },
        loadComponent: () => import('./pages/settings/quan-ly-tai-khoan').then(module => module.QuanLyTaiKhoanComponent) },
      { path: 'ho-so', loadComponent: () => import('./pages/settings/ho-so-tai-khoan').then(module => module.HoSoTaiKhoanComponent) },
      { path: 'ho-so/doi-mat-khau', component: DoiMatKhauComponent, data: { tuNguyen: true } },
      
      // Mặc định cứ gõ /admin là tự động nhảy sang /admin/dashboard
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' } 
    ]
  },

  // 3. Bẫy lỗi: Gõ link bậy bạ -> Đá về login
  { path: '**', redirectTo: 'login' }
];