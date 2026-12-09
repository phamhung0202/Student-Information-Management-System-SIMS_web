import React from 'react';
import { NavLink } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { 
  LayoutDashboard, 
  Users, 
  BookOpen, 
  Award, 
  UserCog, 
  GraduationCap, 
  BookMarked,
  Calendar,
  ClipboardList
} from 'lucide-react';

const Sidebar = ({ isCollapsed }) => {
  const { user } = useAuth();
  const role = user?.role || '';

  return (
    <aside className={`app-sidebar ${isCollapsed ? 'collapsed' : ''}`}>
      <div className="sidebar-brand justify-content-center">
        <GraduationCap className="text-info me-2 flex-shrink-0" size={34} />
        {!isCollapsed && <span className="text-white fw-bold fs-3">SIMS</span>}
      </div>

      <ul className="sidebar-nav">
        {/* Common Dashboard / Home */}
        <li>
          <NavLink to="/dashboard" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Home">
            <LayoutDashboard size={20} className="flex-shrink-0" />
            {!isCollapsed && <span>Home</span>}
          </NavLink>
        </li>

        {/* Admin Navigation */}
        {role === 'Admin' && (
          <>
            <li className="mt-3 mb-1 px-3">
              {!isCollapsed && <small className="text-uppercase text-secondary fw-bold" style={{ fontSize: '0.7rem' }}>Academic management</small>}
            </li>
            <li>
              <NavLink to="/students" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage students">
                <Users size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Students</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/lecturers" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage lecturers">
                <GraduationCap size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Lecturers</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/semesters" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage academic terms">
                <Calendar size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Academic terms</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/rooms" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage rooms">
                <BookOpen size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Rooms</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/courses" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage courses">
                <BookOpen size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Courses</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/classes" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage classes">
                <Users size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Classes</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/admin/timetable" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage timetables">
                <Calendar size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Timetable</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/admin/attendance" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Monitor attendance">
                <ClipboardList size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Attendance</span>}
              </NavLink>
            </li>
            <li className="mt-3 mb-1 px-3">
              {!isCollapsed && <small className="text-uppercase text-secondary fw-bold" style={{ fontSize: '0.7rem' }}>System</small>}
            </li>
            <li>
              <NavLink to="/users" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage accounts">
                <UserCog size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>User accounts</span>}
              </NavLink>
            </li>
          </>
        )}

        {/* Lecturer Navigation */}
        {role === 'Lecturer' && (
          <>
            <li className="mt-3 mb-1 px-3">
              {!isCollapsed && <small className="text-uppercase text-secondary fw-bold" style={{ fontSize: '0.7rem' }}>Teaching</small>}
            </li>
            <li>
              <NavLink to="/lecturer/courses" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Assigned courses">
                <BookMarked size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>My courses</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/lecturer/attendance" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Take attendance">
                <ClipboardList size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Attendance</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/lecturer/timetable" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Weekly timetable">
                <Calendar size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Weekly Timetable</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/lecturer/grades" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Manage grades">
                <Award size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Grades</span>}
              </NavLink>
            </li>
          </>
        )}

        {/* Student Navigation */}
        {role === 'Student' && (
          <>
            <li className="mt-3 mb-1 px-3">
              {!isCollapsed && <small className="text-uppercase text-secondary fw-bold" style={{ fontSize: '0.7rem' }}>Learning</small>}
            </li>
            <li>
              <NavLink to="/student/courses" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Courses">
                <BookOpen size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>My courses</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/student/timetable" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="Weekly timetable">
                <Calendar size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Weekly Timetable</span>}
              </NavLink>
            </li>
            <li>
              <NavLink to="/student/records" className={({ isActive }) => `nav-item-link ${isActive ? 'active' : ''}`} title="My grades">
                <Award size={20} className="flex-shrink-0" />
                {!isCollapsed && <span>Academic results</span>}
              </NavLink>
            </li>
          </>
        )}
      </ul>
    </aside>
  );
};

export default Sidebar;
