import React, { useState } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import Sidebar from '../components/Sidebar';
import Navbar from '../components/Navbar';

const MainLayout = () => {
  const [isCollapsed, setIsCollapsed] = useState(false);
  const location = useLocation();

  const getPageTitle = (pathname) => {
    if (pathname === '/dashboard' || pathname.endsWith('/dashboard')) return 'Home';
    if (pathname.includes('/students')) return 'Student Records';
    if (pathname.includes('/lecturers')) return 'Lecturer Management';
    if (pathname.includes('/semesters')) return 'Academic Terms';
    if (pathname.includes('/classes')) return 'Class Management';
    if (pathname.includes('/courses')) return 'Course Management';
    if (pathname.includes('/enrollments')) return 'Course Enrollments';
    if (pathname.includes('/users')) return 'User Account Management';
    if (pathname.includes('/lecturer/courses')) return 'Assigned Courses';
    if (pathname.includes('/lecturer/grades')) return 'Grade Management';
    if (pathname.includes('/student/courses')) return 'Course Overview';
    if (pathname.includes('/student/records')) return 'Academic Results';
    if (pathname.includes('/profile')) return 'Account & Profile';
    return 'Student Information Management System (SIMS)';
  };

  return (
    <div className="app-container">
      <Sidebar isCollapsed={isCollapsed} />
      <div className={`app-main ${isCollapsed ? 'sidebar-collapsed' : ''}`}>
        <Navbar 
          onToggleSidebar={() => setIsCollapsed(!isCollapsed)} 
          pageTitle={getPageTitle(location.pathname)} 
        />
        <main className="page-content fade-in">
          <Outlet />
        </main>
      </div>
    </div>
  );
};

export default MainLayout;
