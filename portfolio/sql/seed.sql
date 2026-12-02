
-- SAMPLE COURSES
INSERT INTO portfolio.course (code, title, description)
VALUES
('WEB101', 'Web Development', 'Projects involving website design and development.'),
('GD101', 'Graphic Design', 'Projects involving graphic design and visual communication.'),
('ANIM101', 'Animation', 'Projects involving animation and multimedia.'),
('MM101', 'Multimedia Design', 'Creative multimedia projects and activities.');

-- SAMPLE PROJECTS
INSERT INTO portfolio.project
(course_id, title, description, video_url)
SELECT course_id, 'Personal Portfolio Website',
       'A website showcasing personal information, skills, and projects.',
       'https://www.youtube.com/watch?v=ScMzIvxBSi4'
FROM portfolio.course WHERE code = 'WEB101'

UNION ALL

SELECT course_id, 'Poster Design',
       'A creative poster design project.',
       NULL
FROM portfolio.course WHERE code = 'GD101'

UNION ALL

SELECT course_id, '2D Animation',
       'A short 2D animation project.',
       NULL
FROM portfolio.course WHERE code = 'ANIM101'

UNION ALL

SELECT course_id, 'Multimedia Presentation',
       'A multimedia presentation project.',
       NULL
FROM portfolio.course WHERE code = 'MM101';

-- SAMPLE PROJECT IMAGES
INSERT INTO portfolio.project_image (project_id, image_url)
SELECT project_id,
       'https://images.unsplash.com/photo-1498050108023-c5249f4df085'
FROM portfolio.project
WHERE title = 'Personal Portfolio Website'

UNION ALL

SELECT project_id,
       'https://images.unsplash.com/photo-1541701494587-cb58502866ab'
FROM portfolio.project
WHERE title = 'Poster Design'

UNION ALL

SELECT project_id,
       'https://images.unsplash.com/photo-1550745165-9bc0b252726f'
FROM portfolio.project
WHERE title = '2D Animation'

UNION ALL

SELECT project_id,
       'https://images.unsplash.com/photo-1516321318423-f06f85e504b3'
FROM portfolio.project
WHERE title = 'Multimedia Presentation';
