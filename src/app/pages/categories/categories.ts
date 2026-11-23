import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http'; // Bắt buộc import HttpClient

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './categories.html',
  styleUrls: ['./categories.css']
})
export class CategoriesComponent implements OnInit {
  categories: any[] = [];
  isLoading: boolean = true;
  isModalOpen: boolean = false; 

  newCategoryName: string = '';

  // Tiêm HttpClient vào constructor
  constructor(private http: HttpClient) {}

  ngOnInit() {
    this.loadCategories();
  }

  // Hàm kéo dữ liệu từ Database
  loadCategories() {
    this.isLoading = true;
    this.http.get<any[]>('http://localhost:5000/api/categories').subscribe({
      next: (data) => {
        this.categories = data;
        this.isLoading = false;
      },
      error: (err) => {
        console.error('Lỗi tải danh mục:', err);
        this.isLoading = false; // Lỗi cũng phải tắt vòng xoay
      }
    });
  }

  // Hàm thêm danh mục mới
  saveCategory() {
    if (!this.newCategoryName.trim()) {
      alert('Vui lòng nhập tên danh mục!');
      return;
    }

    // Tạo object payload (chú ý chữ 'name' phải khớp với property trong DTO bên .NET)
    const payload = { name: this.newCategoryName };

    this.http.post('http://localhost:5000/api/categories', payload).subscribe({
      next: (res) => {
        alert('Thêm danh mục thành công!');
        this.newCategoryName = ''; // Xóa trắng ô nhập
        this.closeModal();         // Đóng popup lại
        this.loadCategories();     // Refresh ngay cái bảng để hiện danh mục vừa thêm
      },
      error: (err) => {
        console.error('Lỗi khi thêm danh mục:', err);
        alert('Lỗi kết nối hoặc Backend từ chối lưu!');
      }
    });
  }

  openModal() { this.isModalOpen = true; }
  
  closeModal() { 
    this.isModalOpen = false;
    this.newCategoryName = ''; // Khi bấm Hủy/Đóng cũng nên reset lại form
  }
}