import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from './context/AuthContext';
import { DialogProvider } from './context/DialogContext';
import { ProtectedRoute } from './components/ProtectedRoute';
import MainLayout from './layouts/MainLayout';

// Pages
import Login from './pages/Login';
import Dashboard from './pages/Dashboard';
import Students from './pages/Students';
import Lecturers from './pages/Lecturers';
import Semesters from './pages/Semesters';
import Classes from './pages/Classes';
import Courses from './pages/Courses';
import Enrollments from './pages/Enrollments';
import { LecturerCourses } from './pages/LecturerCourses';
import { LecturerGrades } from './pages/LecturerGrades';
import Rooms from './pages/Rooms';
import Timetable from './pages/Timetable';
import Attendance from './pages/Attendance';
import { StudentCourses, StudentRecords } from './pages/StudentPortal';
import { UsersManagement, Profile } from './pages/UsersAndProfile';

function App() {
  return (
    <AuthProvider>
      <DialogProvider>
        <BrowserRouter>
        <Routes>
          {/* Public Routes */}
          <Route path="/login" element={<Login />} />

          {/* Protected Application Layout */}
          <Route element={<ProtectedRoute><MainLayout /></ProtectedRoute>}>
            <Route path="/dashboard" element={<Dashboard />} />
            <Route path="/profile" element={<Profile />} />

            {/* Admin Routes */}
            <Route path="/students" element={<ProtectedRoute allowedRoles={['Admin']}><Students /></ProtectedRoute>} />
            <Route path="/lecturers" element={<ProtectedRoute allowedRoles={['Admin']}><Lecturers /></ProtectedRoute>} />
            <Route path="/semesters" element={<ProtectedRoute allowedRoles={['Admin']}><Semesters /></ProtectedRoute>} />
            <Route path="/rooms" element={<ProtectedRoute allowedRoles={['Admin']}><Rooms /></ProtectedRoute>} />
            <Route path="/classes" element={<ProtectedRoute allowedRoles={['Admin']}><Classes /></ProtectedRoute>} />
            <Route path="/admin/timetable" element={<ProtectedRoute allowedRoles={['Admin']}><Timetable /></ProtectedRoute>} />
            <Route path="/admin/attendance" element={<ProtectedRoute allowedRoles={['Admin']}><Attendance /></ProtectedRoute>} />
            <Route path="/courses" element={<ProtectedRoute allowedRoles={['Admin']}><Courses /></ProtectedRoute>} />
            <Route path="/enrollments" element={<ProtectedRoute allowedRoles={['Admin']}><Enrollments /></ProtectedRoute>} />
            <Route path="/users" element={<ProtectedRoute allowedRoles={['Admin']}><UsersManagement /></ProtectedRoute>} />

            {/* Lecturer Routes */}
            <Route path="/lecturer/courses" element={<ProtectedRoute allowedRoles={['Lecturer']}><LecturerCourses /></ProtectedRoute>} />
            <Route path="/lecturer/attendance" element={<ProtectedRoute allowedRoles={['Lecturer']}><Attendance /></ProtectedRoute>} />
            <Route path="/lecturer/timetable" element={<ProtectedRoute allowedRoles={['Lecturer']}><Timetable /></ProtectedRoute>} />
            <Route path="/lecturer/grades" element={<ProtectedRoute allowedRoles={['Lecturer']}><LecturerGrades /></ProtectedRoute>} />

            {/* Student Routes */}
            <Route path="/student/courses" element={<ProtectedRoute allowedRoles={['Student']}><StudentCourses /></ProtectedRoute>} />
            <Route path="/student/timetable" element={<ProtectedRoute allowedRoles={['Student']}><Timetable /></ProtectedRoute>} />
            <Route path="/student/records" element={<ProtectedRoute allowedRoles={['Student']}><StudentRecords /></ProtectedRoute>} />
          </Route>

          {/* Fallback */}
          <Route path="*" element={<Navigate to="/dashboard" replace />} />
        </Routes>
      </BrowserRouter>
      </DialogProvider>
    </AuthProvider>
  );
}

export default App;
