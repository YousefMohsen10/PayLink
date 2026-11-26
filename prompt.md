I am working on a project called PayLink, and I want to set up Docker for the project to make it easier to run the application and its services together.

## Technologies Used

- Frontend: React + Vite
- Backend: ASP.NET Core Web API (.NET 10)
- Database: SQL Server
- Docker & Docker Compose

## What I Want to Do

I want to containerize the main parts of the project:

1. Create a Dockerfile for the frontend.
2. Create a Dockerfile for the backend.
3. Set up SQL Server as a Docker container.
4. Use Docker Compose to manage and run all containers together.
5. Configure the connection between the backend and the database.
6. Use environment variables for configuration.
7. Add a volume to make sure database data is not lost when containers stop or restart.
8. Configure the necessary ports.
9. Add health checks to make sure the services are running properly.
10. Add `.dockerignore` files to avoid copying unnecessary files into the images.

## Important Notes

- For this phase, I only want to focus on Docker setup.
- I don't want to implement the actual payment functionality yet.
- I don't want to add the Mock Billers in this phase.
- I want to keep the existing project structure and avoid unnecessary changes to the application code.

## Expected Result

My goal is to run the whole project using just one command:

`docker compose up --build`

After running this command, the frontend, backend, and database should start successfully, and the backend should be able to connect to SQL Server.

I also want to make sure that the database data is preserved using Docker volumes.
