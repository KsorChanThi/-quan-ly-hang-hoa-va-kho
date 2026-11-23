import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class ApiService {
  private http = inject(HttpClient);
  private baseUrl = environment.apiUrl;

  getProducts() {
    return this.http.get(`${this.baseUrl}/products`);
  }

  createCategory(data: any) {
    return this.http.post(`${this.baseUrl}/categories`, data);
  }
}