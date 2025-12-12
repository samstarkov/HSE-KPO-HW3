CREATE DATABASE filestoring_db;
CREATE DATABASE fileanalysis_db;

GRANT ALL PRIVILEGES ON DATABASE filestoring_db TO postgres;
GRANT ALL PRIVILEGES ON DATABASE fileanalysis_db TO postgres;

\c filestoring_db;

CREATE SCHEMA IF NOT EXISTS file_storage;

CREATE TABLE file_storage.files (
    file_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    file_name VARCHAR(255) NOT NULL,
    content TEXT NOT NULL,
    file_hash VARCHAR(64),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

GRANT ALL ON SCHEMA file_storage TO postgres;
GRANT ALL ON ALL TABLES IN SCHEMA file_storage TO postgres;
GRANT ALL ON ALL SEQUENCES IN SCHEMA file_storage TO postgres;

SELECT 'File Storage database schema created successfully!' as status;

\c fileanalysis_db;

CREATE SCHEMA IF NOT EXISTS file_analysis;

CREATE TABLE file_analysis.analysis_results (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    file_id UUID NOT NULL,
    paragraph_count INTEGER NOT NULL DEFAULT 0,
    word_count INTEGER NOT NULL DEFAULT 0,
    character_count INTEGER NOT NULL DEFAULT 0,
    analysis_date TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    
    CONSTRAINT analysis_results_counts_check CHECK (
        paragraph_count >= 0 AND 
        word_count >= 0 AND 
        character_count >= 0
    )
);

CREATE TABLE file_analysis.comparison_results (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    file_id_1 UUID NOT NULL,
    file_id_2 UUID NOT NULL,
    similarity_percentage DECIMAL(5,2) NOT NULL,
    is_plagiarism BOOLEAN NOT NULL DEFAULT FALSE,
    comparison_date TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    algorithm_used VARCHAR(50) DEFAULT 'cosine_similarity',
    
    CONSTRAINT comparison_results_similarity_check CHECK (
        similarity_percentage >= 0 AND similarity_percentage <= 100
    ),
    CONSTRAINT comparison_results_different_files CHECK (file_id_1 != file_id_2)
);

GRANT ALL ON SCHEMA file_analysis TO postgres;
GRANT ALL ON ALL TABLES IN SCHEMA file_analysis TO postgres;
GRANT ALL ON ALL SEQUENCES IN SCHEMA file_analysis TO postgres;

SELECT 'File Analysis database schema created successfully!' as status;

SELECT 'All microservices databases initialized successfully!' as final_status;
