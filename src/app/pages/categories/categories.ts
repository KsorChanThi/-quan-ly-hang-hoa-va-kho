import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './categories.html',
  styleUrls: ['./categories.css']
})
export class CategoriesComponent implements OnInit {
  categories: any[] = [];
  isLoading: boolean = true;
  isModalOpen: boolean = false; // Trạng thái đóng/mở popup

  ngOnInit() {
    setTimeout(() => {
      this.categories = [];
      this.isLoading = false;
    }, 1500);
  }

  openModal() { this.isModalOpen = true; }
  closeModal() { this.isModalOpen = false; }
}