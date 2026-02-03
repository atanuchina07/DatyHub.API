using API.Controllers;
using API.DTO;       // MemberDto
using API.Entities;
using API.Helpers;   // UserParams (if lives here) - adjust as needed
using API.Interfaces; // IUserRepository
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace API.Test
{
    public class UserControllerTest
    {

        private readonly UsersController _sut;

        private readonly Mock<IUserRepository> _userRepositoryMock = new Mock<IUserRepository>();

        private readonly Mock<IMapper> _mapperMock = new Mock<IMapper>();

        private readonly Mock<IPhotoService> _photoServiceMock = new Mock<IPhotoService>();

        public UserControllerTest()
        {
            _sut = new UsersController(_userRepositoryMock.Object, _mapperMock.Object, _photoServiceMock.Object);
        }

        [Fact]
        public async Task GetAllUsers_SetsUsername_CallsRepo_ReturnsOkWithPagedResult()
        {
            // Arrange
            var username = "Atanu";
            // Prepare a sample paged list result
            var sampleMembers = new List<MemberDto>
            {
                new MemberDto { UserName = "bob" },
                //new MemberDto { UserName = "Atanu" },
                new MemberDto { UserName = "Alice" },
            };


            // Capture the UserParams passed into repository
            UserParams? capturedParams = null;
            var testList = new PagedList<MemberDto>(sampleMembers, 1, 10, 2);
            // Setup repository mock: when GetmemberAsync is called with any UserParams, return our paged result
            _userRepositoryMock
                    .Setup(r => r.GetmemberAsync(It.IsAny<UserParams>()))
                    .ReturnsAsync(() => testList);

            // Create controller with mocks (use real controller constructor)
            // Note: your controller signature was: UsersController(IUserRepository userRepository, IMapper mapper, IPhotoService photoService)
            // If your IPhotoService type is available in tests, replace object mock with Mock<IPhotoService>.
            //Provide HttpContext with a Name claim so User.GetUserAsync() reads the username 
            var httpContext = new DefaultHttpContext();
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, username) }, "TestAuth"));
            _sut.ControllerContext = new ControllerContext { HttpContext = httpContext };
            // Create userParams (query params)
            var userParams = new UserParams { PageNumber = 1, PageSize = 10 };

            // Act
            var actionResult = await _sut.GetAllUsers(userParams);

            // Assert - action returns OkObjectResult
            var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);

            var finalResult = Assert.IsAssignableFrom<PagedList<MemberDto>>(okResult.Value);

            Assert.Equal(2, finalResult.Count);

            Assert.DoesNotContain(finalResult, u => u.UserName == username);

        }
        [Fact]
        public async Task Getusers_Action_Metho()

        {

            //Arrange
            var username = "Atanu";

            var appUser = new AppUser
            {
                UserName = username,
                KnownAs = username,
                Gender = "Male",
                City = "Kolkata",
                Country = "India"
            };
            var memberDto = new MemberDto
            {
                UserName = username
            };

            _userRepositoryMock
                .Setup(r => r.GetUserByUsernameAsync(username))
                .ReturnsAsync(() => appUser);

            _mapperMock
               .Setup(r => r.Map<MemberDto>(appUser))
               .Returns(() => memberDto);

            //Act
            var User = await _sut.GetUsers(username);
            //Assert

            var actionResult = Assert.IsType<ActionResult<MemberDto>>(User);

            var result = actionResult.Value;
            Assert.NotNull(User);
            Assert.Equal(username, result!.UserName);
        }
        [Fact]
        public async Task GetUserById_Action_Metho()

        {

            //Arrange
            var userid = 79;
            var username = "Atanu";

            var appUser = new AppUser
            {
                Id = userid,
                UserName = username,
                KnownAs = username,
                Gender = "Male",
                City = "Kolkata",
                Country = "India"
            };
            var memberDto = new MemberDto
            {
                Id =appUser.Id,
                UserName = appUser.UserName,
                KnownAs = appUser.KnownAs,
                Gender = appUser.Gender,
                City = appUser.City,
                Country = appUser.Country
            };

            _userRepositoryMock
                .Setup(r => r.GetUserByIdAsync(userid))
                .ReturnsAsync(() => appUser);

            _mapperMock
               .Setup(r => r.Map<MemberDto>(appUser))
               .Returns(() => memberDto);

            //Act

            var User = await _sut.GetUserById(userid);

            //Assert

            // verify repo + mapper were called once
            _userRepositoryMock.Verify(r => r.GetUserByIdAsync(userid), Times.Once);
            _mapperMock.Verify(m => m.Map<MemberDto>(appUser), Times.Once);

            var result = User.Value;

            // 1) The Value should not be null (means NotFound() was NOT returned)
            Assert.NotNull(result);

            Assert.Equal(userid, result!.Id);
        }

    }
}