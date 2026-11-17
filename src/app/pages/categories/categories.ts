import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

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
  isModalOpen: boolean = false; // Trạng thái đóng/mở popup

  newCategoryName: string = '';

  saveCategory() {
    console.log('Tên danh mục mới:', this.newCategoryName);
    alert('Thêm danh mục thành công!');
  }

  ngOnInit() {
    setTimeout(() => {
      this.categories = [];
      this.isLoading = false;
    }, 1500);
  }

  openModal() { this.isModalOpen = true; }
  closeModal() { this.isModalOpen = false; }
}