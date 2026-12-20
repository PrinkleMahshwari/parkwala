// src/layouts/PublicLayout.jsx
import { Outlet } from 'react-router-dom';
import Header from '../components/Header.jsx';
import Footer from '../components/Footer.jsx';

export default function PublicLayout({ children }) {
  return (
    <div className="pw-page">
      <Header />
      <main className="pw-main">{children ?? <Outlet />}</main>
      <Footer />
    </div>
  );
}