import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { NotificationService } from '../../services/notification';
import { CommonModule } from '@angular/common';
import { Auth } from '../../core/services/auth';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './admin.html',
  styleUrl: './admin.css'
})
export class AdminComponent {
  router = inject(Router);
  private readonly _auth = inject(Auth);
  readonly phien = this._auth.phien;
  readonly tenVaiTro: Record<string, string> = { Admin: 'Quản trị viên', ThuKho: 'Thủ kho', NhanVienKho: 'Nhân viên kho' };
  notificationService = inject(NotificationService);

  // Biến điều khiển bật/tắt Dropdown
  showNotifMenu = false;
  showAdminMenu = false;
  sidebarMo = false;

  DoiSidebar(): void {
    this.sidebarMo = !this.sidebarMo;
    this.showNotifMenu = false;
    this.showAdminMenu = false;
  }

  DongSidebar(): void {
    this.sidebarMo = false;
  }

  toggleNotifMenu() {
    this.showNotifMenu = !this.showNotifMenu;
    this.showAdminMenu = false; // Tắt menu kia nếu đang mở
    if (this.showNotifMenu) {
      this.notificationService.markAllAsRead(); // Xóa chấm đỏ khi mở
    }
  }

  toggleAdminMenu() {
    this.showAdminMenu = !this.showAdminMenu;
    this.showNotifMenu = false; // Tắt menu kia nếu đang mở
  }

  logout() {
    this._auth.DangXuat();
    this.router.navigate(['/login']); // Trở về trang đăng nhập
  }
}