import React from 'react';
import { useAuth } from '../context/AuthContext';
import { 
  Sparkles, 
  Compass, 
  GraduationCap, 
  ShieldCheck, 
  BookOpen 
} from 'lucide-react';

const Dashboard = () => {
  const { user } = useAuth();

  const fullName = user?.fullName || 'User';
  
  const getRoleDetails = () => {
    switch (user?.role) {
      case 'Admin':
        return {
          title: 'Administrator',
          icon: <ShieldCheck size={16} className="text-danger" />,
          badgeClass: 'badge-role-admin'
        };
      case 'Lecturer':
        return {
          title: 'Lecturer',
          icon: <BookOpen size={16} className="text-primary" />,
          badgeClass: 'badge-role-lecturer'
        };
      case 'Student':
        return {
          title: 'Student',
          icon: <GraduationCap size={16} className="text-teal" style={{ color: '#14b8a6' }} />,
          badgeClass: 'badge-role-student'
        };
      default:
        return {
          title: user?.role || 'User',
          icon: <Sparkles size={16} className="text-warning" />,
          badgeClass: 'bg-secondary'
        };
    }
  };

  const roleDetails = getRoleDetails();

  const motivationalQuote = user?.role === 'Lecturer'
    ? '"Plant a seed of knowledge each day, and patiently nurture it until it bears fruit."'
    : '"Move forward by 1% each day; with persistence, you can go further than you imagine."';

  return (
    <div className="home-page d-flex flex-column" style={{ minHeight: 'calc(100vh - 64px - 3rem)', height: '100%' }}>
      {/* Central Full-Height Welcome Hero Banner */}
      <div 
        className="card border-0 text-white position-relative overflow-hidden shadow-lg flex-grow-1 d-flex flex-column justify-content-center align-items-center text-center p-4 p-md-5"
        style={{
          background: 'radial-gradient(circle at 20% 15%, rgba(45, 212, 191, 0.28) 0%, transparent 45%), radial-gradient(circle at 80% 85%, rgba(13, 148, 136, 0.32) 0%, transparent 50%), radial-gradient(circle at 50% 50%, rgba(15, 118, 110, 0.22) 0%, transparent 65%), linear-gradient(135deg, #0c2022 0%, #123a3d 35%, #064044 70%, #042f36 100%)',
          borderRadius: '24px',
          minHeight: 'calc(100vh - 64px - 3rem)',
          boxShadow: '0 24px 50px -15px rgba(6, 64, 68, 0.45), 0 12px 25px -10px rgba(13, 148, 136, 0.3)'
        }}
      >
        {/* Subtle decorative glow orbs */}
        <div 
          className="position-absolute rounded-circle pointer-events-none"
          style={{
            top: '-70px',
            right: '-70px',
            width: '320px',
            height: '320px',
            background: 'radial-gradient(circle, rgba(45, 212, 191, 0.2) 0%, transparent 70%)',
            filter: 'blur(45px)'
          }}
        />
        <div 
          className="position-absolute rounded-circle pointer-events-none"
          style={{
            bottom: '-60px',
            left: '-60px',
            width: '280px',
            height: '280px',
            background: 'radial-gradient(circle, rgba(20, 184, 166, 0.18) 0%, transparent 70%)',
            filter: 'blur(40px)'
          }}
        />

        <div className="position-relative w-100 mx-auto d-flex flex-column align-items-center justify-content-center" style={{ zIndex: 1, maxWidth: '900px' }}>
          {/* 1. Role Badge */}
          <div className="d-inline-flex align-items-center gap-2 px-3 py-1.5 rounded-pill bg-white bg-opacity-10 text-white small fw-semibold mb-3 border border-white border-opacity-10 backdrop-blur shadow-sm">
            {roleDetails.icon}
            <span className="text-white-90">{roleDetails.title}</span>
            <span className="text-white-50">•</span>
            <span className="text-white-50">SIMS Portal</span>
          </div>
          
          {/* 2. Single-line Welcome Greeting */}
          <div className="w-100 overflow-hidden mb-4">
            <h1 
              className="fw-extrabold text-white mb-0"
              style={{
                fontSize: 'clamp(1.6rem, 1.25rem + 1.8vw, 2.75rem)',
                whiteSpace: 'nowrap',
                textOverflow: 'ellipsis',
                overflow: 'hidden',
                letterSpacing: '-0.5px',
                lineHeight: 1.3,
                fontWeight: 800
              }}
              title={`Welcome back, ${fullName}`}
            >
              Welcome back, <span style={{ color: '#2dd4bf' }}>{fullName}</span>
            </h1>
          </div>

          {/* 3. Centered Motivational Quote Box */}
          <div className="d-flex justify-content-center w-100">
            <div 
              className="px-4 py-3.5 rounded-4 position-relative"
              style={{
                backgroundColor: 'rgba(255, 255, 255, 0.08)',
                border: '1px solid rgba(255, 255, 255, 0.15)',
                backdropFilter: 'blur(16px)',
                boxShadow: '0 8px 32px 0 rgba(0, 0, 0, 0.25)',
                maxWidth: '680px',
                width: '100%'
              }}
            >
              <p 
                className="fst-italic text-white fw-medium mb-0" 
                style={{ 
                  fontSize: 'clamp(1rem, 0.95rem + 0.35vw, 1.25rem)', 
                  lineHeight: '1.65',
                  color: '#f8fafc',
                  letterSpacing: '0.2px'
                }}
              >
                {motivationalQuote}
              </p>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

export default Dashboard;
