export const STANDARD_MAJORS = [
  'Software Engineering',
  'Semiconductor Technology',
  'Business Administration',
  'Marketing',
  'Graphic Design'
];

const MAJOR_DISPLAY_NAMES = {
  'Kỹ thuật phần mềm': 'Software Engineering',
  'Công nghệ bán dẫn': 'Semiconductor Technology',
  'Quản trị kinh doanh': 'Business Administration',
  'Thiết kế đồ họa': 'Graphic Design'
};

export const getMajorDisplayName = (major) => MAJOR_DISPLAY_NAMES[major] || major;

export const getClassDisplayName = (className) =>
  typeof className === 'string' ? className.replace(/^Lớp\s+/u, 'Class ') : className;

export const getCohortDisplayName = (cohortName) =>
  typeof cohortName === 'string' ? cohortName.replace(/^Khóa\s+/u, 'Cohort ') : cohortName;

export const SEMESTER_OPTIONS = [
  'Spring',
  'Summer',
  'Fall'
];
