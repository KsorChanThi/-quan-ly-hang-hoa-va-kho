import { Routes } from '@angular/router';

// --- LAYOUTS ---
import { AuthComponent } from './layouts/auth/auth';
import { AdminComponent } from './layouts/admin/admin';

// --- PAGES ---
import { LoginComponent } from './pages/login/login';
import { DashboardComponent } from './pages/dashboard/dashboard';
import { ProductsComponent } from './pages/products/products';
import { CategoriesComponent } from './pages/categories/categories';
import { ImportComponent } from './pages/import/import';
import { ExportComponent } from './pages/export/export';
import { SuppliersComponent } from './pages/suppliers/suppliers';
import { ReportsComponent } from './pages/reports/reports';
import { SettingsComponent } from './pages/settings/settings';

export const routes: Routes = [
  // 1. Luồng chưa đăng nhập (Auth Layout)
  {
    path: '',
    component: AuthComponent,
    children: [
      { path: 'login', component: LoginComponent },
      { path: '', redirectTo: 'login', pathMatch: 'full' }
    ]
  },
  
  // 2. Luồng đã đăng nhập (Admin Layout)
  {
    path: 'admin',
    component: AdminComponent,
    children: [
      { path: 'dashboard', component: DashboardComponent },
      { path: 'products', component: ProductsComponent },
      { path: 'categories', component: CategoriesComponent },
      { path: 'import', component: ImportComponent },
      { path: 'export', component: ExportComponent },
      { path: 'suppliers', component: SuppliersComponent },
      { path: 'reports', component: ReportsComponent },
      { path: 'settings', component: SettingsComponent },
      
      // Mặc định cứ gõ /admin là tự động nhảy sang /admin/dashboard
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' } 
    ]
  },

  // 3. Bẫy lỗi: Gõ link bậy bạ -> Đá về login
  { path: '**', redirectTo: 'login' }
];