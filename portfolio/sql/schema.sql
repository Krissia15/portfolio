
CREATE SCHEMA IF NOT EXISTS portfolio;

CREATE TABLE portfolio.course (
    course_id BIGINT GENERATED ALWAYS AS IDENTITY,
    code VARCHAR(20) NOT NULL,
    title VARCHAR(150) NOT NULL,
    description TEXT,

    CONSTRAINT pk_course PRIMARY KEY (course_id),
    CONSTRAINT uq_course_code UNIQUE (code),
    CONSTRAINT ck_course_code_not_blank
        CHECK (LENGTH(TRIM(code)) > 0),
    CONSTRAINT ck_course_title_not_blank
        CHECK (LENGTH(TRIM(title)) > 0)
);

CREATE TABLE portfolio.project (
    project_id BIGINT GENERATED ALWAYS AS IDENTITY,
    course_id BIGINT NOT NULL,
    title VARCHAR(150) NOT NULL,
    description TEXT,
    video_url TEXT,

    CONSTRAINT pk_project PRIMARY KEY (project_id),
    CONSTRAINT fk_project_course
        FOREIGN KEY (course_id)
        REFERENCES portfolio.course(course_id)
        ON DELETE RESTRICT,
    CONSTRAINT ck_project_title_not_blank
        CHECK (LENGTH(TRIM(title)) > 0)
);

CREATE TABLE portfolio.project_image (
    project_id BIGINT NOT NULL,
    image_url TEXT NOT NULL,

    CONSTRAINT pk_project_image
        PRIMARY KEY (project_id, image_url),
    CONSTRAINT fk_project_image_project
        FOREIGN KEY (project_id)
        REFERENCES portfolio.project(project_id)
        ON DELETE CASCADE,
    CONSTRAINT ck_project_image_url_not_blank
        CHECK (LENGTH(TRIM(image_url)) > 0)
);
